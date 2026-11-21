package dev.eragonwien.mediastorage.data.remote

import dev.eragonwien.mediastorage.proto.MediaDetailsRequest
import dev.eragonwien.mediastorage.proto.MediaDetailsResponse
import dev.eragonwien.mediastorage.proto.MediaDownloadChunk
import dev.eragonwien.mediastorage.proto.MediaDownloadRequest
import dev.eragonwien.mediastorage.proto.MediaFeedRequest
import dev.eragonwien.mediastorage.proto.MediaFeedResponse
import io.grpc.stub.StreamObserver
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.suspendCancellableCoroutine
import kotlinx.coroutines.withContext
import java.io.File
import java.io.FileOutputStream
import kotlin.coroutines.resume
import kotlin.coroutines.resumeWithException

/**
 * Data source interacting with gRPC MediaService for feed retrieval and full media downloads.
 */
class MediaRemoteDataSource(
    private val grpcClientProvider: GrpcClientProvider
) {

    suspend fun getMediaFeed(
        pageSize: Int = 50,
        cursor: String? = null,
        filterMimePrefix: String? = null
    ): Result<MediaFeedResponse> = withContext(Dispatchers.IO) {
        try {
            val stub = grpcClientProvider.getMediaBlockingStub()
            val builder = MediaFeedRequest.newBuilder().setPageSize(pageSize)
            if (!cursor.isNullOrBlank()) builder.setCursor(cursor)
            if (!filterMimePrefix.isNullOrBlank()) builder.setFilterMimePrefix(filterMimePrefix)
            val response = stub.getMediaFeed(builder.build())
            Result.success(response)
        } catch (e: Throwable) {
            Result.failure(e)
        }
    }

    suspend fun getMediaDetails(mediaId: String): Result<MediaDetailsResponse> = withContext(Dispatchers.IO) {
        try {
            val stub = grpcClientProvider.getMediaBlockingStub()
            val request = MediaDetailsRequest.newBuilder().setMediaId(mediaId).build()
            val response = stub.getMediaDetails(request)
            Result.success(response)
        } catch (e: Throwable) {
            Result.failure(e)
        }
    }

    suspend fun downloadMediaFile(
        mediaId: String,
        targetFile: File,
        onProgress: ((bytesRead: Long) -> Unit)? = null
    ): Result<File> = withContext(Dispatchers.IO) {
        try {
            if (targetFile.exists() && targetFile.length() > 0L) {
                return@withContext Result.success(targetFile)
            }
            targetFile.parentFile?.mkdirs()
            val tempFile = File(targetFile.parentFile, "${targetFile.name}.tmp")
            val stub = grpcClientProvider.getMediaStub()

            suspendCancellableCoroutine { continuation ->
                val fos = FileOutputStream(tempFile)
                var totalBytes = 0L

                val request = MediaDownloadRequest.newBuilder()
                    .setMediaId(mediaId)
                    .build()

                stub.getMediaDownload(request, object : StreamObserver<MediaDownloadChunk> {
                    override fun onNext(chunk: MediaDownloadChunk) {
                        try {
                            chunk.data.writeTo(fos)
                            totalBytes += chunk.data.size()
                            onProgress?.invoke(totalBytes)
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
                                    IllegalStateException("Could not commit downloaded file to $targetFile")
                                )
                            }
                        } catch (e: Throwable) {
                            tempFile.delete()
                            if (continuation.isActive) continuation.resumeWithException(e)
                        }
                    }
                })
            }
            Result.success(targetFile)
        } catch (e: Throwable) {
            Result.failure(e)
        }
    }
}
