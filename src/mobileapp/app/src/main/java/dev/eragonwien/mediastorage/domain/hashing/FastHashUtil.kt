package dev.eragonwien.mediastorage.domain.hashing

import android.content.Context
import android.net.Uri
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import java.io.InputStream
import java.nio.ByteBuffer
import java.nio.ByteOrder

/**
 * High-performance, pure Kotlin implementation of xxHash64.
 * Operates efficiently over streaming inputs with 64KB chunk buffers on Dispatchers.IO.
 */
object FastHashUtil {

    private const val PRIME64_1 = -7046029254386353131L // 0x9E3779B185EBCA87L
    private const val PRIME64_2 = -4417276706814146461L // 0xC2B2AE3D27D4EB4FL
    private const val PRIME64_3 = 1609587929392839161L  // 0x165667B19E3779F9L
    private const val PRIME64_4 = -8796714831421723037L // 0x85EBCA77C2B2AE63L
    private const val PRIME64_5 = 2870177450012600261L  // 0x27D4EB2F165667C5L

    const val DEFAULT_BUFFER_SIZE = 64 * 1024 // 64 KB streaming buffer

    suspend fun hashUri(context: Context, uri: Uri): String = withContext(Dispatchers.IO) {
        val inputStream = context.contentResolver.openInputStream(uri)
            ?: throw IllegalArgumentException("Cannot open input stream for URI: $uri")
        inputStream.use { stream ->
            hashStream(stream)
        }
    }

    suspend fun hashStream(
        inputStream: InputStream,
        bufferSize: Int = DEFAULT_BUFFER_SIZE,
        seed: Long = 0L
    ): String = withContext(Dispatchers.IO) {
        val hasher = StreamingXxHash64(seed)
        val buffer = ByteArray(bufferSize)
        var bytesRead: Int
        while (inputStream.read(buffer).also { bytesRead = it } != -1) {
            if (bytesRead > 0) {
                hasher.update(buffer, 0, bytesRead)
            }
        }
        val hash = hasher.digest()
        formatHex(hash)
    }

    fun hashBytes(bytes: ByteArray, offset: Int = 0, length: Int = bytes.size, seed: Long = 0L): String {
        val hasher = StreamingXxHash64(seed)
        hasher.update(bytes, offset, length)
        return formatHex(hasher.digest())
    }

    fun formatHex(value: Long): String {
        return String.format("%016x", value)
    }

    private class StreamingXxHash64(private val seed: Long) {
        private var v1 = seed + PRIME64_1 + PRIME64_2
        private var v2 = seed + PRIME64_2
        private var v3 = seed + 0L
        private var v4 = seed - PRIME64_1

        private var totalLen: Long = 0L
        private val mem = ByteArray(32)
        private var memSize: Int = 0

        fun update(input: ByteArray, offset: Int, length: Int) {
            var index = offset
            var remaining = length
            totalLen += length.toLong()

            if (memSize + remaining < 32) {
                System.arraycopy(input, index, mem, memSize, remaining)
                memSize += remaining
                return
            }

            if (memSize > 0) {
                val needed = 32 - memSize
                System.arraycopy(input, index, mem, memSize, needed)
                processStripe(mem, 0)
                index += needed
                remaining -= needed
                memSize = 0
            }

            while (remaining >= 32) {
                processStripe(input, index)
                index += 32
                remaining -= 32
            }

            if (remaining > 0) {
                System.arraycopy(input, index, mem, 0, remaining)
                memSize = remaining
            }
        }

        private fun processStripe(src: ByteArray, offset: Int) {
            v1 = round(v1, readLongLE(src, offset))
            v2 = round(v2, readLongLE(src, offset + 8))
            v3 = round(v3, readLongLE(src, offset + 16))
            v4 = round(v4, readLongLE(src, offset + 24))
        }

        fun digest(): Long {
            var h64: Long

            if (totalLen >= 32) {
                h64 = java.lang.Long.rotateLeft(v1, 1) +
                        java.lang.Long.rotateLeft(v2, 7) +
                        java.lang.Long.rotateLeft(v3, 12) +
                        java.lang.Long.rotateLeft(v4, 18)

                h64 = mergeRound(h64, v1)
                h64 = mergeRound(h64, v2)
                h64 = mergeRound(h64, v3)
                h64 = mergeRound(h64, v4)
            } else {
                h64 = seed + PRIME64_5
            }

            h64 += totalLen

            var offset = 0
            while (offset + 8 <= memSize) {
                val k1 = round(0L, readLongLE(mem, offset))
                h64 = java.lang.Long.rotateLeft(h64 xor k1, 27) * PRIME64_1 + PRIME64_4
                offset += 8
            }

            if (offset + 4 <= memSize) {
                val k1 = (readIntLE(mem, offset).toLong() and 0xFFFFFFFFL) * PRIME64_1
                h64 = java.lang.Long.rotateLeft(h64 xor k1, 23) * PRIME64_2 + PRIME64_3
                offset += 4
            }

            while (offset < memSize) {
                val k1 = (mem[offset].toLong() and 0xFFL) * PRIME64_5
                h64 = java.lang.Long.rotateLeft(h64 xor k1, 11) * PRIME64_1
                offset++
            }

            h64 = h64 xor (h64 ushr 33)
            h64 *= PRIME64_2
            h64 = h64 xor (h64 ushr 29)
            h64 *= PRIME64_3
            h64 = h64 xor (h64 ushr 32)

            return h64
        }

        private fun round(acc: Long, input: Long): Long {
            var v = acc + input * PRIME64_2
            v = java.lang.Long.rotateLeft(v, 31)
            return v * PRIME64_1
        }

        private fun mergeRound(acc: Long, v: Long): Long {
            val vPrime = round(0L, v)
            return (acc xor vPrime) * PRIME64_1 + PRIME64_4
        }

        private fun readLongLE(b: ByteArray, offset: Int): Long {
            return (b[offset].toLong() and 0xFFL) or
                    ((b[offset + 1].toLong() and 0xFFL) shl 8) or
                    ((b[offset + 2].toLong() and 0xFFL) shl 16) or
                    ((b[offset + 3].toLong() and 0xFFL) shl 24) or
                    ((b[offset + 4].toLong() and 0xFFL) shl 32) or
                    ((b[offset + 5].toLong() and 0xFFL) shl 40) or
                    ((b[offset + 6].toLong() and 0xFFL) shl 48) or
                    ((b[offset + 7].toLong() and 0xFFL) shl 56)
        }

        private fun readIntLE(b: ByteArray, offset: Int): Int {
            return (b[offset].toInt() and 0xFF) or
                    ((b[offset + 1].toInt() and 0xFF) shl 8) or
                    ((b[offset + 2].toInt() and 0xFF) shl 16) or
                    ((b[offset + 3].toInt() and 0xFF) shl 24)
        }
    }
}
