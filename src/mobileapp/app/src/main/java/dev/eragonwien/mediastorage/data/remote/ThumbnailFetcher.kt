package dev.eragonwien.mediastorage.data.remote

import android.content.Context
import coil.ImageLoader
import coil.decode.DataSource
import coil.decode.ImageSource
import coil.fetch.FetchResult
import coil.fetch.Fetcher
import coil.fetch.SourceResult
import coil.key.Keyer
import coil.request.Options
import dev.eragonwien.mediastorage.proto.ThumbnailChunk
import dev.eragonwien.mediastorage.proto.ThumbnailRequest
import io.grpc.stub.StreamObserver
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.suspendCancellableCoroutine
import kotlinx.coroutines.withContext
import okio.FileSystem
import okio.Path.Companion.toOkioPath
import java.io.File
import java.io.FileOutputStream
import kotlin.coroutines.resume
import kotlin.coroutines.resumeWithException

/**
 * Model representing a gRPC thumbnail request for Coil image loading.
 */
data class ThumbnailModel(
    val mediaId: String,
    val targetSize: Int = 256
)

/**
 * Custom Coil Keyer for unique disk and memory cache addressing.
 */
class ThumbnailKeyer : Keyer<ThumbnailModel> {
    override fun key(data: ThumbnailModel, options: Options): String {
        return "thumb_${data.mediaId}_${data.targetSize}"
    }
}

/**
 * Custom Coil Fetcher that streams thumbnail bytes from the backend via gRPC
 * and caches them locally on disk.
 */
class ThumbnailFetcher(
    private val model: ThumbnailModel,
    private val options: Options,
    private val grpcClientProvider: GrpcClientProvider,
    private val cacheDir: File
) : Fetcher {

    override suspend fun fetch(): FetchResult = withContext(Dispatchers.IO) {
        val thumbsDir = File(cacheDir, "thumbnails").apply { if (!exists()) mkdirs() }
        val targetFile = File(thumbsDir, "thumb_${model.mediaId}_${model.targetSize}.jpg")

        if (!targetFile.exists() || targetFile.length() == 0L) {
            val stub = grpcClientProvider.getMediaStub()
            val tempFile = File(thumbsDir, "thumb_${model.mediaId}_${model.targetSize}.tmp")

            suspendCancellableCoroutine { continuation ->
                val fos = FileOutputStream(tempFile)
                val request = ThumbnailRequest.newBuilder()
                    .setMediaId(model.mediaId)
                    .setTargetSize(model.targetSize)
                    .build()

                val callObserver = object : StreamObserver<ThumbnailChunk> {
                    override fun onNext(chunk: ThumbnailChunk) {
                        try {
                            chunk.data.writeTo(fos)
                        } catch (e: Throwable) {
                            try { fos.close() } catch (_: Throwable) {}
                            tempFile.delete()
                            if (continuation.isActive) continuation.resumeWithException(e)
                        }
                    }

                    override fun onError(t: Throwable) {
                        try { fos.close() } catch (_: Throwable) {}
                        tempFile.delete()
                        if (continuation.isActive) continuation.resumeWithException(t)
                    }

                    override fun onCompleted() {
                        try {
                            fos.flush()
                            fos.close()
                            if (tempFile.renameTo(targetFile)) {
                                if (continuation.isActive) continuation.resume(Unit)
                            } else {
                                if (continuation.isActive) continuation.resumeWithException(
                                    IllegalStateException("Failed to commit thumbnail to destination")
                                )
                            }
                        } catch (e: Throwable) {
                            tempFile.delete()
                            if (continuation.isActive) continuation.resumeWithException(e)
                        }
                    }
                }

                stub.getThumbnail(request, callObserver)
            }
        }

        SourceResult(
            source = ImageSource(file = targetFile.toOkioPath(), fileSystem = FileSystem.SYSTEM),
            mimeType = "image/jpeg",
            dataSource = DataSource.DISK
        )
    }

    class Factory(
        private val context: Context,
        private val grpcClientProvider: GrpcClientProvider
    ) : Fetcher.Factory<ThumbnailModel> {
        override fun create(data: ThumbnailModel, options: Options, imageLoader: ImageLoader): Fetcher {
            return ThumbnailFetcher(data, options, grpcClientProvider, context.cacheDir)
        }
    }
}
