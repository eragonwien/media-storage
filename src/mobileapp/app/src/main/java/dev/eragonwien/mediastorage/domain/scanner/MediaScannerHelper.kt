package dev.eragonwien.mediastorage.domain.scanner

import android.content.ContentUris
import android.content.Context
import android.graphics.BitmapFactory
import android.media.ExifInterface
import android.media.MediaMetadataRetriever
import android.net.Uri
import android.os.Build
import android.provider.DocumentsContract
import android.provider.MediaStore
import android.webkit.MimeTypeMap
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import java.text.SimpleDateFormat
import java.util.Locale
import java.util.TimeZone

/**
 * Scans local storage directories (SAF document trees or MediaStore) to discover media files
 * and extracts authentic metadata (original capture timestamp via EXIF/video headers, dimensions, duration).
 */
object MediaScannerHelper {

    private val EXIF_DATE_FORMATS = listOf(
        "yyyy:MM:dd HH:mm:ss",
        "yyyy-MM-dd HH:mm:ss",
        "yyyy:MM:dd'T'HH:mm:ss",
        "yyyy-MM-dd'T'HH:mm:ss"
    )

    private val VIDEO_DATE_FORMATS = listOf(
        "yyyyMMdd'T'HHmmss.SSS'Z'",
        "yyyyMMdd'T'HHmmss'Z'",
        "yyyy-MM-dd'T'HH:mm:ss.SSS'Z'",
        "yyyy-MM-dd'T'HH:mm:ss'Z'",
        "yyyyMMdd'T'HHmmss",
        "yyyy-MM-dd HH:mm:ss"
    )

    /**
     * Recursively scans a folder represented by a SAF document tree URI.
     */
    suspend fun scanFolder(
        context: Context,
        treeUriString: String,
        folderDisplayName: String
    ): List<ScannedMediaItem> = withContext(Dispatchers.IO) {
        val results = mutableListOf<ScannedMediaItem>()

        if (treeUriString.startsWith("content://media/")) {
            return@withContext scanMediaStore(context, folderDisplayName)
        }

        val treeUri = Uri.parse(treeUriString)
        try {
            val rootDocId = DocumentsContract.getTreeDocumentId(treeUri)
            scanDocumentChildrenRecursive(
                context = context,
                treeUri = treeUri,
                parentDocId = rootDocId,
                currentRelativePath = folderDisplayName,
                folderDisplayName = folderDisplayName,
                results = results
            )
        } catch (e: Exception) {
            // If tree traversal fails (e.g., permission issue or legacy URI), attempt MediaStore fallback
            if (results.isEmpty()) {
                val mediaStoreFallback = scanMediaStore(context, folderDisplayName)
                results.addAll(mediaStoreFallback)
            }
        }

        results
    }

    /**
     * Recursive helper traversing DocumentsContract child documents under a SAF tree.
     */
    private fun scanDocumentChildrenRecursive(
        context: Context,
        treeUri: Uri,
        parentDocId: String,
        currentRelativePath: String,
        folderDisplayName: String,
        results: MutableList<ScannedMediaItem>
    ) {
        val childrenUri = DocumentsContract.buildChildDocumentsUriUsingTree(treeUri, parentDocId)
        val projection = arrayOf(
            DocumentsContract.Document.COLUMN_DOCUMENT_ID,
            DocumentsContract.Document.COLUMN_DISPLAY_NAME,
            DocumentsContract.Document.COLUMN_MIME_TYPE,
            DocumentsContract.Document.COLUMN_SIZE,
            DocumentsContract.Document.COLUMN_LAST_MODIFIED
        )

        try {
            context.contentResolver.query(childrenUri, projection, null, null, null)?.use { cursor ->
                val idCol = cursor.getColumnIndex(DocumentsContract.Document.COLUMN_DOCUMENT_ID)
                val nameCol = cursor.getColumnIndex(DocumentsContract.Document.COLUMN_DISPLAY_NAME)
                val mimeCol = cursor.getColumnIndex(DocumentsContract.Document.COLUMN_MIME_TYPE)
                val sizeCol = cursor.getColumnIndex(DocumentsContract.Document.COLUMN_SIZE)
                val lastModCol = cursor.getColumnIndex(DocumentsContract.Document.COLUMN_LAST_MODIFIED)

                while (cursor.moveToNext()) {
                    val docId = if (idCol != -1) cursor.getString(idCol) else null ?: continue
                    val rawName = if (nameCol != -1) cursor.getString(nameCol) else null
                    val name = rawName ?: "media_${System.currentTimeMillis()}"
                    val mime = if (mimeCol != -1) cursor.getString(mimeCol) ?: "" else ""
                    val size = if (sizeCol != -1) cursor.getLong(sizeCol) else 0L
                    val lastMod = if (lastModCol != -1) cursor.getLong(lastModCol) else System.currentTimeMillis()

                    if (mime == DocumentsContract.Document.MIME_TYPE_DIR) {
                        val subPath = if (currentRelativePath.isEmpty()) name else "$currentRelativePath/$name"
                        scanDocumentChildrenRecursive(
                            context = context,
                            treeUri = treeUri,
                            parentDocId = docId,
                            currentRelativePath = subPath,
                            folderDisplayName = folderDisplayName,
                            results = results
                        )
                    } else if (isMediaMimeType(mime, name)) {
                        val fileUri = DocumentsContract.buildDocumentUriUsingTree(treeUri, docId)
                        val resolvedMime = resolveMimeType(name, mime)
                        val item = extractMetadata(
                            context = context,
                            uri = fileUri,
                            mimeType = resolvedMime,
                            fileName = name,
                            fileSize = size,
                            lastModified = lastMod,
                            relativePath = currentRelativePath,
                            originalFolder = folderDisplayName
                        ).copy(documentId = docId)
                        results.add(item)
                    }
                }
            }
        } catch (_: Exception) {
            // Ignore access errors on individual directories and continue
        }
    }

    /**
     * Scans MediaStore for images and videos with optional folder path filtering.
     */
    suspend fun scanMediaStore(
        context: Context,
        folderFilter: String? = null
    ): List<ScannedMediaItem> = withContext(Dispatchers.IO) {
        val results = mutableListOf<ScannedMediaItem>()

        // Images
        queryMediaStore(
            context = context,
            contentUri = MediaStore.Images.Media.EXTERNAL_CONTENT_URI,
            isVideo = false,
            folderFilter = folderFilter,
            results = results
        )

        // Videos
        queryMediaStore(
            context = context,
            contentUri = MediaStore.Video.Media.EXTERNAL_CONTENT_URI,
            isVideo = true,
            folderFilter = folderFilter,
            results = results
        )

        results
    }

    private fun queryMediaStore(
        context: Context,
        contentUri: Uri,
        isVideo: Boolean,
        folderFilter: String?,
        results: MutableList<ScannedMediaItem>
    ) {
        val projection = mutableListOf(
            MediaStore.MediaColumns._ID,
            MediaStore.MediaColumns.DISPLAY_NAME,
            MediaStore.MediaColumns.MIME_TYPE,
            MediaStore.MediaColumns.SIZE,
            MediaStore.MediaColumns.DATE_MODIFIED,
            MediaStore.MediaColumns.WIDTH,
            MediaStore.MediaColumns.HEIGHT
        )

        val dateTakenColumn = if (isVideo) {
            MediaStore.Video.VideoColumns.DATE_TAKEN
        } else {
            MediaStore.Images.ImageColumns.DATE_TAKEN
        }
        projection.add(dateTakenColumn)

        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
            projection.add(MediaStore.MediaColumns.RELATIVE_PATH)
        } else {
            @Suppress("DEPRECATION")
            projection.add(MediaStore.MediaColumns.DATA)
        }

        if (isVideo) {
            projection.add(MediaStore.Video.VideoColumns.DURATION)
        }

        val sortOrder = "${MediaStore.MediaColumns.DATE_MODIFIED} DESC"

        try {
            context.contentResolver.query(
                contentUri,
                projection.toTypedArray(),
                null,
                null,
                sortOrder
            )?.use { cursor ->
                val idCol = cursor.getColumnIndexOrThrow(MediaStore.MediaColumns._ID)
                val nameCol = cursor.getColumnIndexOrThrow(MediaStore.MediaColumns.DISPLAY_NAME)
                val mimeCol = cursor.getColumnIndexOrThrow(MediaStore.MediaColumns.MIME_TYPE)
                val sizeCol = cursor.getColumnIndexOrThrow(MediaStore.MediaColumns.SIZE)
                val dateModCol = cursor.getColumnIndexOrThrow(MediaStore.MediaColumns.DATE_MODIFIED)
                val dateTakenCol = cursor.getColumnIndex(dateTakenColumn)
                val widthCol = cursor.getColumnIndex(MediaStore.MediaColumns.WIDTH)
                val heightCol = cursor.getColumnIndex(MediaStore.MediaColumns.HEIGHT)
                val durationCol = if (isVideo) cursor.getColumnIndex(MediaStore.Video.VideoColumns.DURATION) else -1
                val pathCol = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
                    cursor.getColumnIndex(MediaStore.MediaColumns.RELATIVE_PATH)
                } else {
                    @Suppress("DEPRECATION")
                    cursor.getColumnIndex(MediaStore.MediaColumns.DATA)
                }

                while (cursor.moveToNext()) {
                    val id = cursor.getLong(idCol)
                    val rawName = cursor.getString(nameCol)
                    val name = rawName ?: "media_$id"
                    val mime = cursor.getString(mimeCol) ?: (if (isVideo) "video/mp4" else "image/jpeg")
                    val size = cursor.getLong(sizeCol)
                    val dateModSec = cursor.getLong(dateModCol)
                    val lastMod = dateModSec * 1000L
                    val dateTaken = if (dateTakenCol != -1) cursor.getLong(dateTakenCol) else 0L
                    val width = if (widthCol != -1) cursor.getInt(widthCol) else 0
                    val height = if (heightCol != -1) cursor.getInt(heightCol) else 0
                    val duration = if (durationCol != -1) cursor.getLong(durationCol) else 0L
                    val relPath = if (pathCol != -1) cursor.getString(pathCol) ?: "" else ""

                    if (!folderFilter.isNullOrBlank()) {
                        val matchesFolder = relPath.contains(folderFilter, ignoreCase = true) ||
                                name.contains(folderFilter, ignoreCase = true)
                        if (!matchesFolder) continue
                    }

                    val itemUri = ContentUris.withAppendedId(contentUri, id)

                    // Resolve authentic creation date: prefer DATE_TAKEN, fallback to EXIF/metadata or lastModified
                    var creationDate = if (dateTaken > 0L) dateTaken else 0L
                    var resolvedWidth = width
                    var resolvedHeight = height
                    var resolvedDuration = duration

                    if (creationDate <= 0L || resolvedWidth <= 0 || resolvedHeight <= 0) {
                        val extracted = extractMetadata(
                            context = context,
                            uri = itemUri,
                            mimeType = mime,
                            fileName = name,
                            fileSize = size,
                            lastModified = lastMod,
                            relativePath = relPath,
                            originalFolder = folderFilter ?: ""
                        )
                        if (creationDate <= 0L) creationDate = extracted.creationDateUtc
                        if (resolvedWidth <= 0) resolvedWidth = extracted.width
                        if (resolvedHeight <= 0) resolvedHeight = extracted.height
                        if (resolvedDuration <= 0) resolvedDuration = extracted.durationMs
                    }

                    results.add(
                        ScannedMediaItem(
                            uri = itemUri,
                            documentId = id.toString(),
                            fileName = name,
                            mimeType = mime,
                            fileSize = size,
                            lastModified = lastMod,
                            creationDateUtc = creationDate,
                            width = resolvedWidth,
                            height = resolvedHeight,
                            durationMs = resolvedDuration,
                            relativePath = relPath,
                            originalFolder = folderFilter ?: ""
                        )
                    )
                }
            }
        } catch (_: Exception) {
            // Return collected results on query error
        }
    }

    /**
     * Extracts EXIF tags (images) or track metadata (videos) directly from the URI.
     */
    fun extractMetadata(
        context: Context,
        uri: Uri,
        mimeType: String,
        fileName: String,
        fileSize: Long,
        lastModified: Long,
        relativePath: String = "",
        originalFolder: String = ""
    ): ScannedMediaItem {
        var creationDateUtc = 0L
        var width = 0
        var height = 0
        var durationMs = 0L

        val isVideo = mimeType.startsWith("video/") ||
                fileName.endsWith(".mp4", ignoreCase = true) ||
                fileName.endsWith(".mkv", ignoreCase = true) ||
                fileName.endsWith(".mov", ignoreCase = true) ||
                fileName.endsWith(".3gp", ignoreCase = true)

        if (isVideo) {
            // Video metadata extraction via MediaMetadataRetriever
            val retriever = MediaMetadataRetriever()
            try {
                retriever.setDataSource(context, uri)
                val widthStr = retriever.extractMetadata(MediaMetadataRetriever.METADATA_KEY_VIDEO_WIDTH)
                val heightStr = retriever.extractMetadata(MediaMetadataRetriever.METADATA_KEY_VIDEO_HEIGHT)
                val durationStr = retriever.extractMetadata(MediaMetadataRetriever.METADATA_KEY_DURATION)
                val dateStr = retriever.extractMetadata(MediaMetadataRetriever.METADATA_KEY_DATE)

                width = widthStr?.toIntOrNull() ?: 0
                height = heightStr?.toIntOrNull() ?: 0
                durationMs = durationStr?.toLongOrNull() ?: 0L

                // Check video rotation
                val rotationStr = retriever.extractMetadata(MediaMetadataRetriever.METADATA_KEY_VIDEO_ROTATION)
                val rotation = rotationStr?.toIntOrNull() ?: 0
                if (rotation == 90 || rotation == 270) {
                    val temp = width
                    width = height
                    height = temp
                }

                if (!dateStr.isNullOrBlank()) {
                    creationDateUtc = parseVideoDate(dateStr)
                }
            } catch (_: Exception) {
                // Ignore retriever exceptions and fallback to defaults
            } finally {
                try {
                    retriever.release()
                } catch (_: Exception) {}
            }
        } else {
            // Image metadata extraction via ExifInterface
            try {
                context.contentResolver.openInputStream(uri)?.use { stream ->
                    val exif = ExifInterface(stream)

                    val dateTakenStr = exif.getAttribute(ExifInterface.TAG_DATETIME_ORIGINAL)
                        ?: exif.getAttribute(ExifInterface.TAG_DATETIME_DIGITIZED)
                        ?: exif.getAttribute(ExifInterface.TAG_DATETIME)

                    if (!dateTakenStr.isNullOrBlank()) {
                        creationDateUtc = parseExifDate(dateTakenStr)
                    }

                    val orientation = exif.getAttributeInt(
                        ExifInterface.TAG_ORIENTATION,
                        ExifInterface.ORIENTATION_NORMAL
                    )

                    var rawWidth = exif.getAttributeInt(ExifInterface.TAG_IMAGE_WIDTH, 0)
                    var rawHeight = exif.getAttributeInt(ExifInterface.TAG_IMAGE_LENGTH, 0)

                    if (orientation == ExifInterface.ORIENTATION_ROTATE_90 ||
                        orientation == ExifInterface.ORIENTATION_ROTATE_270 ||
                        orientation == ExifInterface.ORIENTATION_TRANSPOSE ||
                        orientation == ExifInterface.ORIENTATION_TRANSVERSE
                    ) {
                        width = rawHeight
                        height = rawWidth
                    } else {
                        width = rawWidth
                        height = rawHeight
                    }
                }
            } catch (_: Exception) {
                // Ignore EXIF parsing error and fallback
            }

            // Fallback for image dimensions using BitmapFactory
            if (width <= 0 || height <= 0) {
                try {
                    context.contentResolver.openInputStream(uri)?.use { stream ->
                        val options = BitmapFactory.Options().apply { inJustDecodeBounds = true }
                        BitmapFactory.decodeStream(stream, null, options)
                        width = options.outWidth
                        height = options.outHeight
                    }
                } catch (_: Exception) {
                    // Ignore decoding error
                }
            }
        }

        // Final fallback for authentic creation date
        if (creationDateUtc <= 0L) {
            creationDateUtc = if (lastModified > 0L) lastModified else System.currentTimeMillis()
        }

        return ScannedMediaItem(
            uri = uri,
            fileName = fileName,
            mimeType = mimeType,
            fileSize = fileSize,
            lastModified = lastModified,
            creationDateUtc = creationDateUtc,
            width = width,
            height = height,
            durationMs = durationMs,
            relativePath = relativePath,
            originalFolder = originalFolder
        )
    }

    fun parseExifDate(dateString: String): Long {
        for (pattern in EXIF_DATE_FORMATS) {
            try {
                val format = SimpleDateFormat(pattern, Locale.US).apply {
                    timeZone = TimeZone.getTimeZone("UTC")
                }
                val date = format.parse(dateString.trim())
                if (date != null && date.time > 0L) {
                    return date.time
                }
            } catch (_: Exception) {}
        }
        return 0L
    }

    fun parseVideoDate(dateString: String): Long {
        for (pattern in VIDEO_DATE_FORMATS) {
            try {
                val format = SimpleDateFormat(pattern, Locale.US).apply {
                    timeZone = TimeZone.getTimeZone("UTC")
                }
                val date = format.parse(dateString.trim())
                if (date != null && date.time > 0L) {
                    return date.time
                }
            } catch (_: Exception) {}
        }
        return 0L
    }

    fun isMediaMimeType(mime: String, fileName: String): Boolean {
        if (mime.startsWith("image/") || mime.startsWith("video/")) return true
        val ext = fileName.substringAfterLast('.', "").lowercase()
        return when (ext) {
            "jpg", "jpeg", "png", "webp", "heic", "heif", "gif", "bmp" -> true
            "mp4", "mkv", "mov", "avi", "3gp", "webm" -> true
            else -> false
        }
    }

    fun resolveMimeType(fileName: String, fallbackMime: String): String {
        if (fallbackMime.isNotBlank() && fallbackMime != "application/octet-stream") {
            return fallbackMime
        }
        val ext = fileName.substringAfterLast('.', "").lowercase()
        val fromExt = MimeTypeMap.getSingleton().getMimeTypeFromExtension(ext)
        if (!fromExt.isNullOrBlank()) {
            return fromExt
        }
        return when (ext) {
            "jpg", "jpeg" -> "image/jpeg"
            "png" -> "image/png"
            "webp" -> "image/webp"
            "heic" -> "image/heic"
            "heif" -> "image/heif"
            "mp4" -> "video/mp4"
            "mkv" -> "video/x-matroska"
            "mov" -> "video/quicktime"
            else -> "application/octet-stream"
        }
    }
}
