package dev.eragonwien.mediastorage.ui.sync

import android.app.Application
import android.net.Uri
import androidx.lifecycle.AndroidViewModel
import androidx.lifecycle.viewModelScope
import androidx.work.WorkInfo
import dev.eragonwien.mediastorage.MediaStorageApp
import dev.eragonwien.mediastorage.data.local.entities.SyncedFolderEntity
import dev.eragonwien.mediastorage.worker.SyncManager
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch

data class ActiveSyncState(
    val isRunning: Boolean = false,
    val progressPercent: Int = 0,
    val status: String = SyncManager.STATUS_IDLE,
    val currentFile: String = "",
    val uploadedCount: Int = 0,
    val totalCount: Int = 0,
    val errorMessage: String? = null
)

class SyncViewModel(application: Application) : AndroidViewModel(application) {

    private val database = (application as MediaStorageApp).database
    private val folderDao = database.syncedFolderDao()

    val folders: StateFlow<List<SyncedFolderEntity>> = folderDao.getAllFoldersFlow()
        .stateIn(viewModelScope, SharingStarted.WhileSubscribed(5000), emptyList())

    private val _activeSyncState = MutableStateFlow(ActiveSyncState())
    val activeSyncState: StateFlow<ActiveSyncState> = _activeSyncState.asStateFlow()

    init {
        viewModelScope.launch {
            SyncManager.getSyncWorkInfoFlow(application).collect { workInfos ->
                val activeWork = workInfos.firstOrNull {
                    it.state == WorkInfo.State.RUNNING || it.state == WorkInfo.State.ENQUEUED
                }

                if (activeWork != null) {
                    val progress = activeWork.progress
                    val percent = progress.getInt(SyncManager.KEY_PROGRESS_PERCENT, 0)
                    val status = progress.getString(SyncManager.KEY_STATUS) ?: SyncManager.STATUS_IDLE
                    val currentFile = progress.getString(SyncManager.KEY_CURRENT_FILE) ?: ""
                    val uploaded = progress.getInt(SyncManager.KEY_UPLOADED_COUNT, 0)
                    val total = progress.getInt(SyncManager.KEY_TOTAL_COUNT, 0)

                    _activeSyncState.value = ActiveSyncState(
                        isRunning = true,
                        progressPercent = percent,
                        status = status,
                        currentFile = currentFile,
                        uploadedCount = uploaded,
                        totalCount = total
                    )
                } else {
                    val lastFinished = workInfos.firstOrNull {
                        it.state == WorkInfo.State.SUCCEEDED || it.state == WorkInfo.State.FAILED
                    }
                    if (lastFinished != null && lastFinished.state == WorkInfo.State.FAILED) {
                        val error = lastFinished.outputData.getString(SyncManager.KEY_ERROR_MESSAGE)
                        _activeSyncState.value = ActiveSyncState(isRunning = false, errorMessage = error)
                    } else {
                        _activeSyncState.value = ActiveSyncState(isRunning = false)
                    }
                }
            }
        }
    }

    fun addFolder(treeUri: Uri, displayName: String) {
        viewModelScope.launch {
            folderDao.insertFolder(
                SyncedFolderEntity(
                    treeUri = treeUri.toString(),
                    displayName = displayName.ifBlank { "Media Folder" }
                )
            )
        }
    }

    fun toggleFolder(folder: SyncedFolderEntity, enabled: Boolean) {
        viewModelScope.launch {
            folderDao.setFolderEnabled(folder.id, enabled)
        }
    }

    fun removeFolder(folder: SyncedFolderEntity) {
        viewModelScope.launch {
            folderDao.deleteFolder(folder)
        }
    }

    fun syncFolder(folderId: Long) {
        SyncManager.enqueueSync(getApplication(), folderId = folderId)
    }

    fun syncAll() {
        SyncManager.enqueueSync(getApplication(), folderId = null)
    }

    fun cancelSync() {
        SyncManager.cancelSync(getApplication())
    }
}
