package dev.eragonwien.mediastorage.ui.settings

import android.app.Application
import androidx.lifecycle.AndroidViewModel
import androidx.lifecycle.viewModelScope
import dev.eragonwien.mediastorage.MediaStorageApp
import dev.eragonwien.mediastorage.data.local.ServerConnectionConfig
import dev.eragonwien.mediastorage.discovery.DiscoveredServer
import dev.eragonwien.mediastorage.discovery.PingResult
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch

data class SettingsUiState(
    val host: String = "192.168.1.120",
    val port: String = "5000",
    val useTls: Boolean = false,
    val isTesting: Boolean = false,
    val pingResult: PingResult? = null,
    val saveMessage: String? = null
)

class SettingsViewModel(application: Application) : AndroidViewModel(application) {

    private val app = application as MediaStorageApp
    private val authDataStore = app.authDataStore
    private val discoveryManager = app.discoveryManager

    val serverConfig: StateFlow<ServerConnectionConfig> = authDataStore.serverConfigFlow
        .stateIn(viewModelScope, SharingStarted.WhileSubscribed(5000), ServerConnectionConfig())

    val discoveredServers: StateFlow<List<DiscoveredServer>> = discoveryManager.discoveredServers
    val isDiscovering: StateFlow<Boolean> = discoveryManager.isDiscovering

    private val _uiState = MutableStateFlow(SettingsUiState())
    val uiState: StateFlow<SettingsUiState> = _uiState.asStateFlow()

    init {
        viewModelScope.launch {
            serverConfig.collect { config ->
                _uiState.value = _uiState.value.copy(
                    host = config.host,
                    port = config.port.toString(),
                    useTls = config.useTls
                )
            }
        }
    }

    fun onHostChanged(newHost: String) {
        _uiState.value = _uiState.value.copy(host = newHost)
    }

    fun onPortChanged(newPort: String) {
        _uiState.value = _uiState.value.copy(port = newPort)
    }

    fun onTlsChanged(useTls: Boolean) {
        _uiState.value = _uiState.value.copy(useTls = useTls)
    }

    fun saveConfig() {
        val portInt = _uiState.value.port.toIntOrNull() ?: 5000
        viewModelScope.launch {
            authDataStore.saveServerConfig(
                ServerConnectionConfig(
                    host = _uiState.value.host.trim(),
                    port = portInt,
                    useTls = _uiState.value.useTls
                )
            )
            _uiState.value = _uiState.value.copy(saveMessage = "Server configuration saved successfully")
        }
    }

    fun testConnection() {
        val host = _uiState.value.host.trim()
        val port = _uiState.value.port.toIntOrNull() ?: 5000
        val useTls = _uiState.value.useTls

        viewModelScope.launch {
            _uiState.value = _uiState.value.copy(isTesting = true, pingResult = null)
            val result = discoveryManager.testConnection(host, port, useTls)
            _uiState.value = _uiState.value.copy(isTesting = false, pingResult = result)
        }
    }

    fun startDiscovery() {
        discoveryManager.startDiscovery()
    }

    fun stopDiscovery() {
        discoveryManager.stopDiscovery()
    }

    fun selectDiscoveredServer(server: DiscoveredServer) {
        _uiState.value = _uiState.value.copy(
            host = server.host,
            port = server.port.toString()
        )
        saveConfig()
    }

    fun dismissSaveMessage() {
        _uiState.value = _uiState.value.copy(saveMessage = null)
    }
}
