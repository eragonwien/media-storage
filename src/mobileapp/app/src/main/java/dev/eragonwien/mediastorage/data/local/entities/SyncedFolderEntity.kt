package dev.eragonwien.mediastorage.data.local.entities

import androidx.room.Entity
import androidx.room.Index
import androidx.room.PrimaryKey

@Entity(
    tableName = "synced_folders",
    indices = [Index(value = ["treeUri"], unique = true)]
)
data class SyncedFolderEntity(
    @PrimaryKey(autoGenerate = true)
    val id: Long = 0,
    val treeUri: String,
    val displayName: String,
    val isEnabled: Boolean = true,
    val lastSyncTimestampUtc: Long = 0L,
    val totalSyncedCount: Int = 0,
    val createdAtUtc: Long = System.currentTimeMillis()
)
