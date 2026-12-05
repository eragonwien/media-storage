package dev.eragonwien.mediastorage.discovery

import android.content.Context
import android.net.nsd.NsdManager
import android.net.nsd.NsdServiceInfo
import android.util.Log
import dev.eragonwien.mediastorage.data.local.AuthDataStore
import dev.eragonwien.mediastorage.data.local.ServerConnectionConfig
import dev.eragonwien.mediastorage.data.remote.SslContextHelper
import dev.eragonwien.mediastorage.proto.DiscoveryServiceGrpc
import dev.eragonwien.mediastorage.proto.PingRequest
import io.grpc.ManagedChannel
import io.grpc.okhttp.OkHttpChannelBuilder
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import java.net.InetAddress
import java.util.concurrent.TimeUnit

data class DiscoveredServer(
    val serviceName: String,
    val host: String,
    val port: Int,
    val lastSeenTimestampUtc: Long = System.currentTimeMillis()
)

data class PingResult(
    val success: Boolean,
    val serverName: String = "",
    val serverVersion: String = "",
    val latencyMs: Long = 0L,
    val errorMessage: String? = null
)

class NetworkDiscoveryManager(
    private val context: Context,
    private val authDataStore: AuthDataStore
) {
    companion object {
        private const val TAG = "NetworkDiscovery"
        const val SERVICE_TYPE_MEDIA_STORAGE = "_mediastorage._tcp."
        const val SERVICE_TYPE_HTTP = "_http._tcp."
    }

    private val nsdManager = context.getSystemService(Context.NSD_SERVICE) as? NsdManager
    private val scope = CoroutineScope(SupervisorJob() + Dispatchers.IO)

    private val _discoveredServers = MutableStateFlow<List<DiscoveredServer>>(emptyList())
    val discoveredServers: StateFlow<List<DiscoveredServer>> = _discoveredServers.asStateFlow()

    private val _isDiscovering = MutableStateFlow(false)
    val isDiscovering: StateFlow<Boolean> = _isDiscovering.asStateFlow()

    private var activeDiscoveryListener: NsdManager.DiscoveryListener? = null

    fun startDiscovery(serviceType: String = SERVICE_TYPE_MEDIA_STORAGE) {
        if (nsdManager == null) {
            Log.w(TAG, "NsdManager is not available on this device.")
            return
        }

        if (_isDiscovering.value) {
            stopDiscovery()
        }

        val listener = object : NsdManager.DiscoveryListener {
            override fun onDiscoveryStarted(regType: String) {
                Log.d(TAG, "Service discovery started: $regType")
                _isDiscovering.value = true
            }

            override fun onServiceFound(serviceInfo: NsdServiceInfo) {
                Log.d(TAG, "Service found: ${serviceInfo.serviceName}")
                try {
                    nsdManager.resolveService(serviceInfo, object : NsdManager.ResolveListener {
                        override fun onResolveFailed(serviceInfo: NsdServiceInfo, errorCode: Int) {
                            Log.e(TAG, "Resolve failed for ${serviceInfo.serviceName}: error $errorCode")
                        }

                        override fun onServiceResolved(serviceInfo: NsdServiceInfo) {
                            val hostAddress = serviceInfo.host?.hostAddress ?: return
                            val port = serviceInfo.port
                            val discovered = DiscoveredServer(
                                serviceName = serviceInfo.serviceName,
                                host = hostAddress,
                                port = port
                            )
                            updateDiscoveredServers(discovered)
                        }
                    })
                } catch (e: Throwable) {
                    Log.w(TAG, "Error initiating resolve for ${serviceInfo.serviceName}", e)
                }
            }

            override fun onServiceLost(serviceInfo: NsdServiceInfo) {
                Log.d(TAG, "Service lost: ${serviceInfo.serviceName}")
                _discoveredServers.value = _discoveredServers.value.filter { it.serviceName != serviceInfo.serviceName }
            }

            override fun onDiscoveryStopped(serviceType: String) {
                Log.d(TAG, "Discovery stopped: $serviceType")
                _isDiscovering.value = false
            }

            override fun onStartDiscoveryFailed(serviceType: String, errorCode: Int) {
                Log.e(TAG, "Discovery start failed: error $errorCode")
                _isDiscovering.value = false
            }

            override fun onStopDiscoveryFailed(serviceType: String, errorCode: Int) {
                Log.e(TAG, "Discovery stop failed: error $errorCode")
                _isDiscovering.value = false
            }
        }

        activeDiscoveryListener = listener
        try {
            nsdManager.discoverServices(serviceType, NsdManager.PROTOCOL_DNS_SD, listener)
        } catch (e: Throwable) {
            Log.e(TAG, "Failed to start discovery", e)
            _isDiscovering.value = false
        }
    }

    fun stopDiscovery() {
        val listener = activeDiscoveryListener ?: return
        try {
            nsdManager?.stopServiceDiscovery(listener)
        } catch (e: Throwable) {
            Log.w(TAG, "Error stopping discovery", e)
        } finally {
            activeDiscoveryListener = null
            _isDiscovering.value = false
        }
    }

    private fun updateDiscoveredServers(newServer: DiscoveredServer) {
        val current = _discoveredServers.value.toMutableList()
        val index = current.indexOfFirst { it.host == newServer.host && it.port == newServer.port }
        if (index >= 0) {
            current[index] = newServer
        } else {
            current.add(newServer)
        }
        _discoveredServers.value = current
    }

    suspend fun saveSelectedServer(host: String, port: Int, useTls: Boolean = false) {
        authDataStore.saveServerConfig(ServerConnectionConfig(host = host, port = port, useTls = useTls))
    }

    suspend fun testConnection(host: String, port: Int, useTls: Boolean = false): PingResult = withContext(Dispatchers.IO) {
        var testChannel: ManagedChannel? = null
        try {
            val startTime = System.currentTimeMillis()
            val channelBuilder = if (useTls) {
                val (socketFactory, _) = SslContextHelper.getSslSocketFactory(context)
                OkHttpChannelBuilder.forAddress(host, port)
                    .useTransportSecurity()
                    .sslSocketFactory(socketFactory)
                    .hostnameVerifier(SslContextHelper.getHostnameVerifier(context))
            } else {
                OkHttpChannelBuilder.forAddress(host, port).usePlaintext()
            }
            testChannel = channelBuilder.build()
            val stub = DiscoveryServiceGrpc.newBlockingStub(testChannel)
                .withDeadlineAfter(5, TimeUnit.SECONDS)

            val response = stub.ping(
                PingRequest.newBuilder()
                    .setClientId("android-discovery-test")
                    .setClientTimestampUtc(startTime)
                    .build()
            )

            val latency = System.currentTimeMillis() - startTime
            PingResult(
                success = response.isReady,
                serverName = response.serverName,
                serverVersion = response.serverVersion,
                latencyMs = latency
            )
        } catch (e: Throwable) {
            PingResult(
                success = false,
                errorMessage = e.message ?: "Failed to connect to $host:$port"
            )
        } finally {
            testChannel?.shutdown()
        }
    }
}
