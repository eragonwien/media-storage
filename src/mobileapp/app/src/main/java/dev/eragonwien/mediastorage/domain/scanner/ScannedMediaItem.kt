package dev.eragonwien.mediastorage.domain.scanner

import android.net.Uri

/**
 * Represents a media item (photo or video) discovered during local scanning.
 * Contains extracted metadata such as authentic creation timestamp, dimensions, and duration.
 */
data class ScannedMediaItem(
    val uri: Uri,
    val documentId: String = "",
    val fileName: String,
    val mimeType: String,
    val fileSize: Long,
    val lastModified: Long,
    val creationDateUtc: Long,
    val width: Int = 0,
    val height: Int = 0,
    val durationMs: Long = 0L,
    val relativePath: String = "",
    val originalFolder: String = ""
)
