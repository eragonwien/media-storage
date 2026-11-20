package dev.eragonwien.mediastorage.data.local.dao

import androidx.room.Dao
import androidx.room.Insert
import androidx.room.OnConflictStrategy
import androidx.room.Query
import androidx.room.Update
import dev.eragonwien.mediastorage.data.local.entities.LocalMediaFingerprintEntity
import kotlinx.coroutines.flow.Flow

@Dao
interface LocalMediaFingerprintDao {

    @Query("SELECT * FROM local_media_fingerprints WHERE uri = :uri LIMIT 1")
    suspend fun getFingerprintByUri(uri: String): LocalMediaFingerprintEntity?

    @Query("SELECT * FROM local_media_fingerprints WHERE userEmail = :userEmail AND contentHash = :hash LIMIT 1")
    suspend fun getFingerprintByHash(userEmail: String, hash: String): LocalMediaFingerprintEntity?

    @Query("SELECT * FROM local_media_fingerprints WHERE userEmail = :userEmail ORDER BY creationDateUtc DESC")
    fun getFingerprintsFlow(userEmail: String): Flow<List<LocalMediaFingerprintEntity>>

    @Query("SELECT * FROM local_media_fingerprints WHERE userEmail = :userEmail AND syncStatus = 'PENDING'")
    suspend fun getPendingSyncFingerprints(userEmail: String): List<LocalMediaFingerprintEntity>

    @Query("SELECT uri, contentHash FROM local_media_fingerprints WHERE userEmail = :userEmail")
    suspend fun getAllUriHashPairsForUser(userEmail: String): List<UriHashTuple>

    @Insert(onConflict = OnConflictStrategy.REPLACE)
    suspend fun insertOrUpdate(fingerprint: LocalMediaFingerprintEntity)

    @Insert(onConflict = OnConflictStrategy.REPLACE)
    suspend fun insertOrUpdateAll(fingerprints: List<LocalMediaFingerprintEntity>)

    @Update
    suspend fun update(fingerprint: LocalMediaFingerprintEntity)

    @Query("UPDATE local_media_fingerprints SET syncStatus = :status, serverMediaId = :serverMediaId WHERE uri = :uri")
    suspend fun updateSyncStatus(uri: String, status: String, serverMediaId: String?)

    @Query("DELETE FROM local_media_fingerprints WHERE uri = :uri")
    suspend fun deleteByUri(uri: String)

    @Query("DELETE FROM local_media_fingerprints WHERE userEmail = :userEmail")
    suspend fun clearForUser(userEmail: String)
}

data class UriHashTuple(
    val uri: String,
    val contentHash: String
)
