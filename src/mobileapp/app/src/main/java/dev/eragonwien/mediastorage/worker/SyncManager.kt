package dev.eragonwien.mediastorage.worker

import android.content.Context
import androidx.work.Constraints
import androidx.work.Data
import androidx.work.ExistingWorkPolicy
import androidx.work.NetworkType
import androidx.work.OneTimeWorkRequestBuilder
import androidx.work.Operation
import androidx.work.OutOfQuotaPolicy
import androidx.work.WorkInfo
import androidx.work.WorkManager
import kotlinx.coroutines.flow.Flow

/**
 * Manages enqueuing, cancellation, and progress tracking of background synchronization jobs.
 */
object SyncManager {

    const val SYNC_WORK_NAME = "dev.eragonwien.mediastorage.SYNC_WORK"

    // Input & Progress Data Keys
    const val KEY_FOLDER_ID = "sync_folder_id"
    const val KEY_PROGRESS_PERCENT = "sync_progress_percent"
    const val KEY_CURRENT_FILE = "sync_current_file"
    const val KEY_UPLOADED_COUNT = "sync_uploaded_count"
    const val KEY_TOTAL_COUNT = "sync_total_count"
    const val KEY_STATUS = "sync_status"
    const val KEY_ERROR_MESSAGE = "sync_error_message"

    // Status Values
    const val STATUS_IDLE = "IDLE"
    const val STATUS_SCANNING = "SCANNING"
    const val STATUS_HASHING = "HASHING"
    const val STATUS_CHECKING = "CHECKING"
    const val STATUS_UPLOADING = "UPLOADING"
    const val STATUS_COMPLETED = "COMPLETED"
    const val STATUS_FAILED = "FAILED"

    /**
     * Enqueues an expedited or foreground sync job for all enabled folders or a specific folder.
     */
    fun enqueueSync(
        context: Context,
        folderId: Long? = null,
        existingWorkPolicy: ExistingWorkPolicy = ExistingWorkPolicy.KEEP
    ): Operation {
        val constraints = Constraints.Builder()
            .setRequiredNetworkType(NetworkType.CONNECTED)
            .build()

        val inputDataBuilder = Data.Builder()
        if (folderId != null) {
            inputDataBuilder.putLong(KEY_FOLDER_ID, folderId)
        }

        val request = OneTimeWorkRequestBuilder<SyncWorker>()
            .setConstraints(constraints)
            .setInputData(inputDataBuilder.build())
            .setExpedited(OutOfQuotaPolicy.RUN_AS_NON_EXPEDITED_WORK_REQUEST)
            .build()

        return WorkManager.getInstance(context)
            .enqueueUniqueWork(SYNC_WORK_NAME, existingWorkPolicy, request)
    }

    /**
     * Cancels any active or scheduled sync operation.
     */
    fun cancelSync(context: Context): Operation {
        return WorkManager.getInstance(context).cancelUniqueWork(SYNC_WORK_NAME)
    }

    /**
     * Returns a Flow observing the state of the active or latest sync work.
     */
    fun getSyncWorkInfoFlow(context: Context): Flow<List<WorkInfo>> {
        return WorkManager.getInstance(context).getWorkInfosForUniqueWorkFlow(SYNC_WORK_NAME)
    }
}
