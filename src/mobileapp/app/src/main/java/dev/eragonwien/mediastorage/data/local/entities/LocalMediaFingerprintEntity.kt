package dev.eragonwien.mediastorage.data.local.entities

import androidx.room.Entity
import androidx.room.Index
import androidx.room.PrimaryKey

@Entity(
    tableName = "local_media_fingerprints",
    indices = [
        Index(value = ["contentHash"]),
        Index(value = ["userEmail"]),
        Index(value = ["userEmail", "contentHash"]),
        Index(value = ["syncStatus"])
    ]
)
data class LocalMediaFingerprintEntity(
    @PrimaryKey
    val uri: String,
    val lastModified: Long,
    val fileSize: Long,
    val contentHash: String,
    val userEmail: String,
    val fileName: String,
    val mimeType: String,
    val creationDateUtc: Long,
    val originalFolderPath: String = "",
    val mediaStoreId: Long? = null,
    val syncStatus: String = "SYNCED", // PENDING, SYNCED, SKIPPED, FAILED
    val serverMediaId: String? = null,
    val lastHashedTimestampUtc: Long = System.currentTimeMillis()
)
