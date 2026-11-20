package dev.eragonwien.mediastorage.auth

import android.content.Context
import androidx.credentials.ClearCredentialStateRequest
import androidx.credentials.CredentialManager
import androidx.credentials.CustomCredential
import androidx.credentials.GetCredentialRequest
import androidx.credentials.exceptions.GetCredentialCancellationException
import androidx.credentials.exceptions.GetCredentialException
import com.google.android.libraries.identity.googleid.GetGoogleIdOption
import com.google.android.libraries.identity.googleid.GoogleIdTokenCredential
import dev.eragonwien.mediastorage.data.local.AuthDataStore
import dev.eragonwien.mediastorage.data.local.AuthProfile
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.first

sealed interface AuthResult {
    data class Success(val profile: AuthProfile) : AuthResult
    data class Failure(val message: String, val throwable: Throwable? = null) : AuthResult
    data object Cancelled : AuthResult
}

class GoogleAuthManager(
    private val context: Context,
    private val authDataStore: AuthDataStore,
    private val googleServerClientId: String
) {
    private val credentialManager = CredentialManager.create(context)

    val currentProfile: Flow<AuthProfile> = authDataStore.authProfileFlow

    suspend fun getActiveToken(): String? {
        val profile = authDataStore.authProfileFlow.first()
        return profile.idToken
    }

    suspend fun signIn(activityContext: Context): AuthResult {
        return try {
            val googleIdOption = GetGoogleIdOption.Builder()
                .setFilterByAuthorizedAccounts(false)
                .setServerClientId(googleServerClientId)
                .setAutoSelectEnabled(false)
                .build()

            val request = GetCredentialRequest.Builder()
                .addCredentialOption(googleIdOption)
                .build()

            val result = credentialManager.getCredential(
                context = activityContext,
                request = request
            )

            when (val credential = result.credential) {
                is CustomCredential -> {
                    if (credential.type == GoogleIdTokenCredential.TYPE_GOOGLE_ID_TOKEN_CREDENTIAL) {
                        val googleIdTokenCredential = GoogleIdTokenCredential.createFrom(credential.data)
                        val profile = AuthProfile(
                            idToken = googleIdTokenCredential.idToken,
                            userId = googleIdTokenCredential.id,
                            userEmail = googleIdTokenCredential.id,
                            displayName = googleIdTokenCredential.displayName,
                            photoUrl = googleIdTokenCredential.profilePictureUri?.toString(),
                            lastRefreshTimestampUtc = System.currentTimeMillis()
                        )
                        authDataStore.saveAuthProfile(profile)
                        AuthResult.Success(profile)
                    } else {
                        AuthResult.Failure("Unsupported custom credential type: ${credential.type}")
                    }
                }
                else -> {
                    AuthResult.Failure("Unexpected credential type: ${credential.javaClass.name}")
                }
            }
        } catch (e: GetCredentialCancellationException) {
            AuthResult.Cancelled
        } catch (e: GetCredentialException) {
            AuthResult.Failure(e.message ?: "Authentication failed", e)
        } catch (e: Throwable) {
            AuthResult.Failure(e.message ?: "Unknown authentication error", e)
        }
    }

    suspend fun signOut(): Result<Unit> {
        return try {
            credentialManager.clearCredentialState(ClearCredentialStateRequest())
            authDataStore.clearAuthProfile()
            Result.success(Unit)
        } catch (e: Throwable) {
            authDataStore.clearAuthProfile()
            Result.failure(e)
        }
    }
}
