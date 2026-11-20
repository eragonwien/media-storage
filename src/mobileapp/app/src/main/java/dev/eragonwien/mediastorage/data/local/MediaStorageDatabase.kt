package dev.eragonwien.mediastorage.data.local

import android.content.Context
import androidx.room.Database
import androidx.room.Room
import androidx.room.RoomDatabase
import dev.eragonwien.mediastorage.data.local.dao.LocalMediaFingerprintDao
import dev.eragonwien.mediastorage.data.local.dao.SyncedFolderDao
import dev.eragonwien.mediastorage.data.local.entities.LocalMediaFingerprintEntity
import dev.eragonwien.mediastorage.data.local.entities.SyncedFolderEntity

@Database(
    entities = [
        SyncedFolderEntity::class,
        LocalMediaFingerprintEntity::class
    ],
    version = 1,
    exportSchema = false
)
abstract class MediaStorageDatabase : RoomDatabase() {

    abstract fun syncedFolderDao(): SyncedFolderDao
    abstract fun localMediaFingerprintDao(): LocalMediaFingerprintDao

    companion object {
        @Volatile
        private var INSTANCE: MediaStorageDatabase? = null

        fun getInstance(context: Context): MediaStorageDatabase {
            return INSTANCE ?: synchronized(this) {
                val instance = Room.databaseBuilder(
                    context.applicationContext,
                    MediaStorageDatabase::class.java,
                    "mediastorage_local.db"
                )
                    .fallbackToDestructiveMigration()
                    .build()
                INSTANCE = instance
                instance
            }
        }
    }
}
