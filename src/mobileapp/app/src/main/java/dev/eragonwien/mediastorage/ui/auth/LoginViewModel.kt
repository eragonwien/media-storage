package dev.eragonwien.mediastorage.ui.auth

import android.app.Application
import android.content.Context
import androidx.lifecycle.AndroidViewModel
import androidx.lifecycle.viewModelScope
import dev.eragonwien.mediastorage.MediaStorageApp
import dev.eragonwien.mediastorage.auth.AuthResult
import dev.eragonwien.mediastorage.data.local.AuthProfile
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch

data class LoginUiState(
    val isLoading: Boolean = false,
    val errorMessage: String? = null
)

class LoginViewModel(application: Application) : AndroidViewModel(application) {

    private val authManager = (application as MediaStorageApp).authManager

    val authProfile: StateFlow<AuthProfile> = authManager.currentProfile
        .stateIn(viewModelScope, SharingStarted.WhileSubscribed(5000), AuthProfile())

    private val _uiState = MutableStateFlow(LoginUiState())
    val uiState: StateFlow<LoginUiState> = _uiState.asStateFlow()

    fun signIn(activityContext: Context, onSuccess: (() -> Unit)? = null) {
        viewModelScope.launch {
            _uiState.value = LoginUiState(isLoading = true, errorMessage = null)
            when (val result = authManager.signIn(activityContext)) {
                is AuthResult.Success -> {
                    _uiState.value = LoginUiState(isLoading = false)
                    onSuccess?.invoke()
                }
                is AuthResult.Failure -> {
                    _uiState.value = LoginUiState(isLoading = false, errorMessage = result.message)
                }
                is AuthResult.Cancelled -> {
                    _uiState.value = LoginUiState(isLoading = false)
                }
            }
        }
    }

    fun signOut() {
        viewModelScope.launch {
            _uiState.value = LoginUiState(isLoading = true)
            authManager.signOut()
            _uiState.value = LoginUiState(isLoading = false)
        }
    }

    fun dismissError() {
        _uiState.value = _uiState.value.copy(errorMessage = null)
    }
}
