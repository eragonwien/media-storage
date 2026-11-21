package dev.eragonwien.mediastorage.worker

import android.app.Notification
import android.app.NotificationChannel
import android.app.NotificationManager
import android.content.Context
import android.content.pm.ServiceInfo
import android.os.Build
import android.provider.Settings
import androidx.core.app.NotificationCompat
import androidx.work.CoroutineWorker
import androidx.work.ForegroundInfo
import androidx.work.WorkManager
import androidx.work.WorkerParameters
import androidx.work.workDataOf
import com.google.protobuf.ByteString
import dev.eragonwien.mediastorage.MediaStorageApp
import dev.eragonwien.mediastorage.data.local.entities.LocalMediaFingerprintEntity
import dev.eragonwien.mediastorage.data.local.entities.SyncedFolderEntity
import dev.eragonwien.mediastorage.domain.hashing.FastHashUtil
import dev.eragonwien.mediastorage.domain.scanner.MediaScannerHelper
import dev.eragonwien.mediastorage.domain.scanner.ScannedMediaItem
import dev.eragonwien.mediastorage.proto.CandidateItem
import dev.eragonwien.mediastorage.proto.CheckCandidatesRequest
import dev.eragonwien.mediastorage.proto.SyncServiceGrpc
import dev.eragonwien.mediastorage.proto.UploadMediaChunk
import dev.eragonwien.mediastorage.proto.UploadMediaMetadata
import dev.eragonwien.mediastorage.proto.UploadMediaSummary
import io.grpc.Status
import io.grpc.stub.StreamObserver
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.suspendCancellableCoroutine
import kotlinx.coroutines.withContext
import java.io.InputStream
import kotlin.coroutines.resume
import kotlin.coroutines.resumeWithException

/**
 * Background worker executing delta synchronizations:
 * - Scans local folders (SAF trees or MediaStore)
 * - Identifies novel or modified files via on-device FastHashUtil (xxHash64)
 * - Queries backend via SyncService.CheckCandidates in batches of 200
 * - Streams novel media files in 64KB chunks via SyncService.UploadMedia
 * - Displays a live foreground notification with real-time percentage bar [###-----] 35%
 * - Supports instant cancellation via WorkManager PendingIntent
 */
class SyncWorker(
    appContext: Context,
    params: WorkerParameters
) : CoroutineWorker(appContext, params) {

    companion object {
        const val CHANNEL_ID = "media_sync_channel"
        const val NOTIFICATION_ID = 1001
        const val BUFFER_SIZE = 64 * 1024 // 64 KB streaming chunk size
        const val BATCH_SIZE = 200        // Candidates batch size for difference check
    }

    private val notificationManager =
        applicationContext.getSystemService(Context.NOTIFICATION_SERVICE) as NotificationManager

    override suspend fun doWork(): Result = withContext(Dispatchers.IO) {
        createNotificationChannel()

        // 1. Initial foreground notification
        setForeground(
            createForegroundInfo(
                title = "Syncing Media: [----------] 0%",
                message = "Initializing sync...",
                progressPercent = 0,
                isIndeterminate = true
            )
        )

        val app = applicationContext as? MediaStorageApp ?: MediaStorageApp.instance
        val authProfile = app.authDataStore.authProfileFlow.first()

        if (!authProfile.isAuthenticated || authProfile.userEmail.isNullOrBlank()) {
            notifyFailure("Sync failed: Not signed in with Google.")
            return@withContext Result.failure(
                workDataOf(SyncManager.KEY_ERROR_MESSAGE to "User is not authenticated.")
            )
        }

        val userEmail = authProfile.userEmail
        val deviceId = Settings.Secure.getString(
            applicationContext.contentResolver,
            Settings.Secure.ANDROID_ID
        ) ?: "${Build.MANUFACTURER}_${Build.MODEL}".replace(" ", "_")

        // 2. Resolve target folders
        val folderId = inputData.getLong(SyncManager.KEY_FOLDER_ID, -1L)
        val foldersToSync: List<SyncedFolderEntity> = if (folderId != -1L) {
            val folder = app.database.syncedFolderDao().getFolderById(folderId)
            if (folder != null) listOf(folder) else emptyList()
        } else {
            app.database.syncedFolderDao().getEnabledFolders()
        }

        if (foldersToSync.isEmpty()) {
            notifyComplete("No folders configured or enabled for synchronization.")
            return@withContext Result.success(
                workDataOf(SyncManager.KEY_STATUS to SyncManager.STATUS_COMPLETED)
            )
        }

        // 3. Scan media items across all designated folders
        updateProgress(
            status = SyncManager.STATUS_SCANNING,
            progressPercent = 0,
            currentFile = "",
            uploadedCount = 0,
            totalCount = 0
        )

        val allScannedItems = mutableListOf<ScannedMediaItem>()
        for (folder in foldersToSync) {
            if (isStopped) return@withContext Result.failure()

            setForeground(
                createForegroundInfo(
                    title = "Scanning folders...",
                    message = "Scanning folder: ${folder.displayName}",
                    progressPercent = 0,
                    isIndeterminate = true
                )
            )

            val folderItems = MediaScannerHelper.scanFolder(
                context = applicationContext,
                treeUriString = folder.treeUri,
                folderDisplayName = folder.displayName
            )
            allScannedItems.addAll(folderItems)
        }

        val distinctItems = allScannedItems.distinctBy { it.uri.toString() }
        if (distinctItems.isEmpty()) {
            notifyComplete("Scan complete: No media files found in selected folders.")
            return@withContext Result.success(
                workDataOf(
                    SyncManager.KEY_STATUS to SyncManager.STATUS_COMPLETED,
                    SyncManager.KEY_TOTAL_COUNT to 0,
                    SyncManager.KEY_UPLOADED_COUNT to 0
                )
            )
        }

        // 4. On-device hashing & local fingerprint caching
        updateProgress(
            status = SyncManager.STATUS_HASHING,
            progressPercent = 0,
            currentFile = "",
            uploadedCount = 0,
            totalCount = distinctItems.size
        )

        val fingerprintDao = app.database.localMediaFingerprintDao()
        val candidateItems = mutableListOf<CandidateItem>()
        val itemLookup = mutableMapOf<String, ScannedMediaItem>()

        for ((index, item) in distinctItems.withIndex()) {
            if (isStopped) return@withContext Result.failure()

            val uriString = item.uri.toString()
            val cachedFingerprint = fingerprintDao.getFingerprintByUri(uriString)

            val contentHash: String = if (
                cachedFingerprint != null &&
                cachedFingerprint.lastModified == item.lastModified &&
                cachedFingerprint.fileSize == item.fileSize &&
                cachedFingerprint.contentHash.isNotBlank()
            ) {
                cachedFingerprint.contentHash
            } else {
                val hashPercent = ((index.toDouble() / distinctItems.size) * 100).toInt()
                if (index % 5 == 0 || index == distinctItems.size - 1) {
                    val bar = formatProgressBar(hashPercent)
                    setForeground(
                        createForegroundInfo(
                            title = "Hashing files: $bar",
                            message = "Analyzing ${index + 1} of ${distinctItems.size}: ${item.fileName}",
                            progressPercent = hashPercent,
                            isIndeterminate = false
                        )
                    )
                }

                val computedHash = FastHashUtil.hashUri(applicationContext, item.uri)
                fingerprintDao.insertOrUpdate(
                    LocalMediaFingerprintEntity(
                        uri = uriString,
                        lastModified = item.lastModified,
                        fileSize = item.fileSize,
                        contentHash = computedHash,
                        userEmail = userEmail,
                        fileName = item.fileName,
                        mimeType = item.mimeType,
                        creationDateUtc = item.creationDateUtc,
                        originalFolderPath = item.originalFolder,
                        syncStatus = cachedFingerprint?.syncStatus ?: "PENDING"
                    )
                )
                computedHash
            }

            val candidate = CandidateItem.newBuilder()
                .setClientItemId(uriString)
                .setContentHash(contentHash)
                .setFileSize(item.fileSize)
                .setCreationDateUtc(item.creationDateUtc)
                .setFileName(item.fileName)
                .setMimeType(item.mimeType)
                .setRelativePath(item.relativePath)
                .build()

            candidateItems.add(candidate)
            itemLookup[uriString] = item
        }

        // 5. Query backend in batches of 200 via SyncService.CheckCandidates
        updateProgress(
            status = SyncManager.STATUS_CHECKING,
            progressPercent = 0,
            currentFile = "",
            uploadedCount = 0,
            totalCount = candidateItems.size
        )

        val syncBlockingStub = app.grpcClientProvider.getSyncBlockingStub()
        val itemsToUpload = mutableListOf<ScannedMediaItem>()
        val candidateHashMap = candidateItems.associate { it.clientItemId to it.contentHash }

        val batches = candidateItems.chunked(BATCH_SIZE)
        for ((batchIndex, batch) in batches.withIndex()) {
            if (isStopped) return@withContext Result.failure()

            setForeground(
                createForegroundInfo(
                    title = "Checking with server...",
                    message = "Checking batch ${batchIndex + 1} of ${batches.size} (${batch.size} files)",
                    progressPercent = 0,
                    isIndeterminate = true
                )
            )

            val checkRequest = CheckCandidatesRequest.newBuilder()
                .setDeviceId(deviceId)
                .addAllCandidates(batch)
                .build()

            val response = try {
                syncBlockingStub.checkCandidates(checkRequest)
            } catch (e: Exception) {
                notifyFailure("Server connection error during candidate check: ${e.message}")
                return@withContext Result.retry()
            }

            for (result in response.resultsList) {
                if (result.alreadyExists) {
                    fingerprintDao.updateSyncStatus(
                        uri = result.clientItemId,
                        status = "SYNCED",
                        serverMediaId = result.existingMediaId
                    )
                } else {
                    val novelItem = itemLookup[result.clientItemId]
                    if (novelItem != null) {
                        itemsToUpload.add(novelItem)
                    }
                }
            }
        }

        // If no novel items exist, finish early
        if (itemsToUpload.isEmpty()) {
            val nowUtc = System.currentTimeMillis()
            for (folder in foldersToSync) {
                app.database.syncedFolderDao().updateSyncProgress(
                    id = folder.id,
                    timestampUtc = nowUtc,
                    count = folder.totalSyncedCount
                )
            }
            notifyComplete("All media is up to date! (0 files needed upload)")
            return@withContext Result.success(
                workDataOf(
                    SyncManager.KEY_STATUS to SyncManager.STATUS_COMPLETED,
                    SyncManager.KEY_TOTAL_COUNT to candidateItems.size,
                    SyncManager.KEY_UPLOADED_COUNT to 0
                )
            )
        }

        // 6. 64KB Chunked streaming upload of novel media via SyncService.UploadMedia
        val totalDeltaBytes = itemsToUpload.sumOf { it.fileSize }
        var completedBytes = 0L
        var successfullyUploadedCount = 0
        val syncStub = app.grpcClientProvider.getSyncStub()

        for ((index, item) in itemsToUpload.withIndex()) {
            if (isStopped) return@withContext Result.failure()

            val progressPercent = if (totalDeltaBytes > 0) {
                ((completedBytes.toDouble() / totalDeltaBytes) * 100).toInt().coerceIn(0, 100)
            } else 0

            val bar = formatProgressBar(progressPercent)
            val notificationText = "Uploading ${index + 1} of ${itemsToUpload.size} ($progressPercent%) - ${item.fileName}"

            setForeground(
                createForegroundInfo(
                    title = "Syncing Media: $bar",
                    message = notificationText,
                    progressPercent = progressPercent,
                    isIndeterminate = false
                )
            )

            updateProgress(
                status = SyncManager.STATUS_UPLOADING,
                progressPercent = progressPercent,
                currentFile = item.fileName,
                uploadedCount = index,
                totalCount = itemsToUpload.size
            )

            val contentHash = candidateHashMap[item.uri.toString()]
                ?: FastHashUtil.hashUri(applicationContext, item.uri)

            val metadata = UploadMediaMetadata.newBuilder()
                .setClientItemId(item.uri.toString())
                .setDeviceId(deviceId)
                .setContentHash(contentHash)
                .setFileName(item.fileName)
                .setMimeType(item.mimeType)
                .setFileSize(item.fileSize)
                .setCreationDateUtc(item.creationDateUtc)
                .setOriginalFolder(item.originalFolder)
                .setWidth(item.width)
                .setHeight(item.height)
                .setDurationMs(item.durationMs)
                .build()

            val inputStream: InputStream? = try {
                applicationContext.contentResolver.openInputStream(item.uri)
            } catch (_: Exception) {
                null
            }

            if (inputStream == null) {
                fingerprintDao.updateSyncStatus(item.uri.toString(), "FAILED", null)
                continue
            }

            val summary: UploadMediaSummary? = try {
                inputStream.use { stream ->
                    streamUpload(
                        syncStub = syncStub,
                        metadata = metadata,
                        inputStream = stream,
                        onChunkWritten = { chunkSize ->
                            completedBytes += chunkSize
                            val livePercent = if (totalDeltaBytes > 0) {
                                ((completedBytes.toDouble() / totalDeltaBytes) * 100).toInt().coerceIn(0, 100)
                            } else 0
                            val liveBar = formatProgressBar(livePercent)
                            setForeground(
                                createForegroundInfo(
                                    title = "Syncing Media: $liveBar",
                                    message = "Uploading ${index + 1} of ${itemsToUpload.size} ($livePercent%) - ${item.fileName}",
                                    progressPercent = livePercent,
                                    isIndeterminate = false
                                )
                            )
                        },
                        isCancelled = { isStopped }
                    )
                }
            } catch (e: Exception) {
                if (isStopped) return@withContext Result.failure()
                null
            }

            if (summary != null && summary.success) {
                fingerprintDao.updateSyncStatus(
                    uri = item.uri.toString(),
                    status = "SYNCED",
                    serverMediaId = summary.mediaId
                )
                successfullyUploadedCount++
            } else {
                fingerprintDao.updateSyncStatus(
                    uri = item.uri.toString(),
                    status = "FAILED",
                    serverMediaId = null
                )
            }
        }

        // 7. Update folder statistics and notify completion
        val finishTimestamp = System.currentTimeMillis()
        for (folder in foldersToSync) {
            app.database.syncedFolderDao().updateSyncProgress(
                id = folder.id,
                timestampUtc = finishTimestamp,
                count = folder.totalSyncedCount + successfullyUploadedCount
            )
        }

        val completionSummary = "Sync complete! Uploaded $successfullyUploadedCount of ${itemsToUpload.size} novel items."
        notifyComplete(completionSummary)

        updateProgress(
            status = SyncManager.STATUS_COMPLETED,
            progressPercent = 100,
            currentFile = "",
            uploadedCount = successfullyUploadedCount,
            totalCount = itemsToUpload.size
        )

        Result.success(
            workDataOf(
                SyncManager.KEY_STATUS to SyncManager.STATUS_COMPLETED,
                SyncManager.KEY_TOTAL_COUNT to itemsToUpload.size,
                SyncManager.KEY_UPLOADED_COUNT to successfullyUploadedCount
            )
        )
    }

    /**
     * Executes client-streaming RPC via gRPC StreamObserver in 64KB blocks.
     */
    private suspend fun streamUpload(
        syncStub: SyncServiceGrpc.SyncServiceStub,
        metadata: UploadMediaMetadata,
        inputStream: InputStream,
        onChunkWritten: suspend (Int) -> Unit,
        isCancelled: () -> Boolean
    ): UploadMediaSummary = suspendCancellableCoroutine { continuation ->
        val lock = Any()
        var isFinished = false
        var summaryResponse: UploadMediaSummary? = null

        val responseObserver = object : StreamObserver<UploadMediaSummary> {
            override fun onNext(value: UploadMediaSummary) {
                summaryResponse = value
            }

            override fun onError(t: Throwable) {
                synchronized(lock) {
                    if (!isFinished) {
                        isFinished = true
                        if (continuation.isActive) {
                            continuation.resumeWithException(t)
                        }
                    }
                }
            }

            override fun onCompleted() {
                synchronized(lock) {
                    if (!isFinished) {
                        isFinished = true
                        if (continuation.isActive) {
                            val res = summaryResponse ?: UploadMediaSummary.newBuilder()
                                .setSuccess(false)
                                .setErrorMessage("Server closed stream without summary.")
                                .build()
                            continuation.resume(res)
                        }
                    }
                }
            }
        }

        val requestObserver = syncStub.uploadMedia(responseObserver)

        continuation.invokeOnCancellation {
            try {
                requestObserver.onError(
                    Status.CANCELLED.withDescription("Sync cancelled by user").asRuntimeException()
                )
            } catch (_: Exception) {}
        }

        try {
            // First chunk: Send Metadata
            val metaChunk = UploadMediaChunk.newBuilder().setMetadata(metadata).build()
            requestObserver.onNext(metaChunk)

            // Streaming payload: 64KB chunks
            val buffer = ByteArray(BUFFER_SIZE)
            var bytesRead: Int
            while (inputStream.read(buffer).also { bytesRead = it } != -1) {
                if (isCancelled()) {
                    requestObserver.onError(
                        Status.CANCELLED.withDescription("Sync cancelled by user").asRuntimeException()
                    )
                    return@suspendCancellableCoroutine
                }

                if (bytesRead > 0) {
                    val payloadChunk = UploadMediaChunk.newBuilder()
                        .setChunk(ByteString.copyFrom(buffer, 0, bytesRead))
                        .build()
                    requestObserver.onNext(payloadChunk)
                    kotlinx.coroutines.runBlocking {
                        onChunkWritten(bytesRead)
                    }
                }
            }

            requestObserver.onCompleted()
        } catch (e: Exception) {
            try {
                requestObserver.onError(e)
            } catch (_: Exception) {}
            synchronized(lock) {
                if (!isFinished) {
                    isFinished = true
                    if (continuation.isActive) {
                        continuation.resumeWithException(e)
                    }
                }
            }
        }
    }

    private suspend fun updateProgress(
        status: String,
        progressPercent: Int,
        currentFile: String,
        uploadedCount: Int,
        totalCount: Int
    ) {
        setProgress(
            workDataOf(
                SyncManager.KEY_STATUS to status,
                SyncManager.KEY_PROGRESS_PERCENT to progressPercent,
                SyncManager.KEY_CURRENT_FILE to currentFile,
                SyncManager.KEY_UPLOADED_COUNT to uploadedCount,
                SyncManager.KEY_TOTAL_COUNT to totalCount
            )
        )
    }

    /**
     * Formats a live visual percentage bar, e.g. [###-------] 35%
     */
    fun formatProgressBar(percent: Int, barLength: Int = 10): String {
        val clamped = percent.coerceIn(0, 100)
        val filled = (clamped * barLength) / 100
        val unfilled = barLength - filled
        return "[${"#".repeat(filled)}${"-".repeat(unfilled)}] $clamped%"
    }

    private fun createForegroundInfo(
        title: String,
        message: String,
        progressPercent: Int,
        isIndeterminate: Boolean
    ): ForegroundInfo {
        val notification = createNotification(title, message, progressPercent, isIndeterminate)
        return if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.UPSIDE_DOWN_CAKE) {
            ForegroundInfo(
                NOTIFICATION_ID,
                notification,
                ServiceInfo.FOREGROUND_SERVICE_TYPE_DATA_SYNC
            )
        } else {
            ForegroundInfo(NOTIFICATION_ID, notification)
        }
    }

    private fun createNotification(
        title: String,
        message: String,
        progressPercent: Int,
        isIndeterminate: Boolean
    ): Notification {
        val cancelPendingIntent = WorkManager.getInstance(applicationContext)
            .createCancelPendingIntent(id)

        val cancelAction = NotificationCompat.Action.Builder(
            android.R.drawable.ic_menu_close_clear_cancel,
            "Cancel",
            cancelPendingIntent
        ).build()

        val builder = NotificationCompat.Builder(applicationContext, CHANNEL_ID)
            .setSmallIcon(android.R.drawable.stat_notify_sync)
            .setContentTitle(title)
            .setContentText(message)
            .setOngoing(true)
            .setOnlyAlertOnce(true)
            .setCategory(NotificationCompat.CATEGORY_PROGRESS)
            .setPriority(NotificationCompat.PRIORITY_LOW)
            .addAction(cancelAction)

        if (isIndeterminate) {
            builder.setProgress(0, 0, true)
        } else {
            val clamped = progressPercent.coerceIn(0, 100)
            builder.setProgress(100, clamped, false)
            builder.setSubText(formatProgressBar(clamped))
        }

        return builder.build()
    }

    private fun notifyComplete(message: String) {
        val notification = NotificationCompat.Builder(applicationContext, CHANNEL_ID)
            .setSmallIcon(android.R.drawable.stat_sys_upload_done)
            .setContentTitle("Media Storage Sync Complete")
            .setContentText(message)
            .setOngoing(false)
            .setAutoCancel(true)
            .setPriority(NotificationCompat.PRIORITY_DEFAULT)
            .build()

        notificationManager.notify(NOTIFICATION_ID + 1, notification)
    }

    private fun notifyFailure(message: String) {
        val notification = NotificationCompat.Builder(applicationContext, CHANNEL_ID)
            .setSmallIcon(android.R.drawable.stat_notify_error)
            .setContentTitle("Media Storage Sync Failed")
            .setContentText(message)
            .setOngoing(false)
            .setAutoCancel(true)
            .setPriority(NotificationCompat.PRIORITY_DEFAULT)
            .build()

        notificationManager.notify(NOTIFICATION_ID + 1, notification)
    }

    private fun createNotificationChannel() {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            val channel = NotificationChannel(
                CHANNEL_ID,
                "Media Synchronization",
                NotificationManager.IMPORTANCE_LOW
            ).apply {
                description = "Displays real-time upload progress and notifications for media sync"
                setShowBadge(false)
            }
            notificationManager.createNotificationChannel(channel)
        }
    }
}
