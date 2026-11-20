package dev.eragonwien.mediastorage.data.local.dao

import androidx.room.Dao
import androidx.room.Delete
import androidx.room.Insert
import androidx.room.OnConflictStrategy
import androidx.room.Query
import androidx.room.Update
import dev.eragonwien.mediastorage.data.local.entities.SyncedFolderEntity
import kotlinx.coroutines.flow.Flow

@Dao
interface SyncedFolderDao {

    @Query("SELECT * FROM synced_folders ORDER BY createdAtUtc ASC")
    fun getAllFoldersFlow(): Flow<List<SyncedFolderEntity>>

    @Query("SELECT * FROM synced_folders WHERE isEnabled = 1 ORDER BY createdAtUtc ASC")
    suspend fun getEnabledFolders(): List<SyncedFolderEntity>

    @Query("SELECT * FROM synced_folders WHERE id = :id LIMIT 1")
    suspend fun getFolderById(id: Long): SyncedFolderEntity?

    @Query("SELECT * FROM synced_folders WHERE treeUri = :treeUri LIMIT 1")
    suspend fun getFolderByUri(treeUri: String): SyncedFolderEntity?

    @Insert(onConflict = OnConflictStrategy.REPLACE)
    suspend fun insertFolder(folder: SyncedFolderEntity): Long

    @Update
    suspend fun updateFolder(folder: SyncedFolderEntity)

    @Delete
    suspend fun deleteFolder(folder: SyncedFolderEntity)

    @Query("UPDATE synced_folders SET lastSyncTimestampUtc = :timestampUtc, totalSyncedCount = :count WHERE id = :id")
    suspend fun updateSyncProgress(id: Long, timestampUtc: Long, count: Int)

    @Query("UPDATE synced_folders SET isEnabled = :enabled WHERE id = :id")
    suspend fun setFolderEnabled(id: Long, enabled: Boolean)
}
