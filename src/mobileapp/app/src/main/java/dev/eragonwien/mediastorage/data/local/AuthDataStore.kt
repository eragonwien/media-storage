package dev.eragonwien.mediastorage.data.local

import android.content.Context
import androidx.datastore.core.DataStore
import androidx.datastore.preferences.core.Preferences
import androidx.datastore.preferences.core.booleanPreferencesKey
import androidx.datastore.preferences.core.edit
import androidx.datastore.preferences.core.intPreferencesKey
import androidx.datastore.preferences.core.longPreferencesKey
import androidx.datastore.preferences.core.stringPreferencesKey
import androidx.datastore.preferences.preferencesDataStore
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.map

val Context.authDataStore: DataStore<Preferences> by preferencesDataStore(name = "auth_preferences")

data class AuthProfile(
    val idToken: String? = null,
    val userId: String? = null,
    val userEmail: String? = null,
    val displayName: String? = null,
    val photoUrl: String? = null,
    val lastRefreshTimestampUtc: Long = 0L
) {
    val isAuthenticated: Boolean
        get() = !idToken.isNullOrBlank() && !userEmail.isNullOrBlank()
}

data class ServerConnectionConfig(
    val host: String = "192.168.1.120",
    val port: Int = 5000,
    val useTls: Boolean = false
)

class AuthDataStore(private val context: Context) {

    companion object {
        private val KEY_ID_TOKEN = stringPreferencesKey("auth_id_token")
        private val KEY_USER_ID = stringPreferencesKey("auth_user_id")
        private val KEY_USER_EMAIL = stringPreferencesKey("auth_user_email")
        private val KEY_DISPLAY_NAME = stringPreferencesKey("auth_display_name")
        private val KEY_PHOTO_URL = stringPreferencesKey("auth_photo_url")
        private val KEY_LAST_REFRESH = longPreferencesKey("auth_last_refresh_utc")

        private val KEY_SERVER_HOST = stringPreferencesKey("server_host")
        private val KEY_SERVER_PORT = intPreferencesKey("server_port")
        private val KEY_SERVER_USE_TLS = booleanPreferencesKey("server_use_tls")
    }

    val authProfileFlow: Flow<AuthProfile> = context.authDataStore.data.map { prefs ->
        AuthProfile(
            idToken = prefs[KEY_ID_TOKEN],
            userId = prefs[KEY_USER_ID],
            userEmail = prefs[KEY_USER_EMAIL],
            displayName = prefs[KEY_DISPLAY_NAME],
            photoUrl = prefs[KEY_PHOTO_URL],
            lastRefreshTimestampUtc = prefs[KEY_LAST_REFRESH] ?: 0L
        )
    }

    val serverConfigFlow: Flow<ServerConnectionConfig> = context.authDataStore.data.map { prefs ->
        ServerConnectionConfig(
            host = prefs[KEY_SERVER_HOST] ?: "192.168.1.120",
            port = prefs[KEY_SERVER_PORT] ?: 5000,
            useTls = prefs[KEY_SERVER_USE_TLS] ?: false
        )
    }

    suspend fun saveAuthProfile(profile: AuthProfile) {
        context.authDataStore.edit { prefs ->
            profile.idToken?.let { prefs[KEY_ID_TOKEN] = it } ?: prefs.remove(KEY_ID_TOKEN)
            profile.userId?.let { prefs[KEY_USER_ID] = it } ?: prefs.remove(KEY_USER_ID)
            profile.userEmail?.let { prefs[KEY_USER_EMAIL] = it } ?: prefs.remove(KEY_USER_EMAIL)
            profile.displayName?.let { prefs[KEY_DISPLAY_NAME] = it } ?: prefs.remove(KEY_DISPLAY_NAME)
            profile.photoUrl?.let { prefs[KEY_PHOTO_URL] = it } ?: prefs.remove(KEY_PHOTO_URL)
            prefs[KEY_LAST_REFRESH] = profile.lastRefreshTimestampUtc
        }
    }

    suspend fun clearAuthProfile() {
        context.authDataStore.edit { prefs ->
            prefs.remove(KEY_ID_TOKEN)
            prefs.remove(KEY_USER_ID)
            prefs.remove(KEY_USER_EMAIL)
            prefs.remove(KEY_DISPLAY_NAME)
            prefs.remove(KEY_PHOTO_URL)
            prefs.remove(KEY_LAST_REFRESH)
        }
    }

    suspend fun saveServerConfig(config: ServerConnectionConfig) {
        context.authDataStore.edit { prefs ->
            prefs[KEY_SERVER_HOST] = config.host
            prefs[KEY_SERVER_PORT] = config.port
            prefs[KEY_SERVER_USE_TLS] = config.useTls
        }
    }
}
