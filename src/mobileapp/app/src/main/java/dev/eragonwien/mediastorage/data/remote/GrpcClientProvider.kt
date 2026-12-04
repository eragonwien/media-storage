package dev.eragonwien.mediastorage.data.remote

import android.content.Context
import dev.eragonwien.mediastorage.data.local.AuthDataStore
import dev.eragonwien.mediastorage.data.local.ServerConnectionConfig
import dev.eragonwien.mediastorage.proto.DiscoveryServiceGrpc
import dev.eragonwien.mediastorage.proto.MediaServiceGrpc
import dev.eragonwien.mediastorage.proto.SyncServiceGrpc
import io.grpc.ManagedChannel
import io.grpc.okhttp.OkHttpChannelBuilder
import kotlinx.coroutines.flow.first
import java.util.concurrent.TimeUnit

class GrpcClientProvider(
    private val context: Context,
    private val authDataStore: AuthDataStore,
    private val tokenProvider: suspend () -> String?
) {
    @Volatile
    private var currentChannel: ManagedChannel? = null

    @Volatile
    private var currentConfig: ServerConnectionConfig? = null

    private val callCredentials = BearerTokenCallCredentials(tokenProvider)

    @Synchronized
    fun getOrCreateChannel(config: ServerConnectionConfig): ManagedChannel {
        val existing = currentChannel
        if (existing != null && currentConfig == config && !existing.isShutdown && !existing.isTerminated) {
            return existing
        }

        existing?.shutdown()

        val builder = if (config.useTls) {
            val (socketFactory, _) = SslContextHelper.getSslSocketFactory(context)
            OkHttpChannelBuilder.forAddress(config.host, config.port)
                .useTransportSecurity()
                .sslSocketFactory(socketFactory)
                .hostnameVerifier(SslContextHelper.getHostnameVerifier(context))
        } else {
            OkHttpChannelBuilder.forAddress(config.host, config.port)
                .usePlaintext()
        }

        builder.keepAliveTime(30, TimeUnit.SECONDS)
        builder.keepAliveTimeout(10, TimeUnit.SECONDS)
        builder.maxInboundMessageSize(32 * 1024 * 1024) // 32MB max message

        val newChannel = builder.build()
        currentChannel = newChannel
        currentConfig = config
        return newChannel
    }

    suspend fun getChannel(): ManagedChannel {
        val config = authDataStore.serverConfigFlow.first()
        return getOrCreateChannel(config)
    }

    suspend fun getDiscoveryStub(authenticated: Boolean = false): DiscoveryServiceGrpc.DiscoveryServiceStub {
        val channel = getChannel()
        val stub = DiscoveryServiceGrpc.newStub(channel)
        return if (authenticated) stub.withCallCredentials(callCredentials) else stub
    }

    suspend fun getDiscoveryBlockingStub(authenticated: Boolean = false): DiscoveryServiceGrpc.DiscoveryServiceBlockingStub {
        val channel = getChannel()
        val stub = DiscoveryServiceGrpc.newBlockingStub(channel)
        return if (authenticated) stub.withCallCredentials(callCredentials) else stub
    }

    suspend fun getSyncStub(): SyncServiceGrpc.SyncServiceStub {
        val channel = getChannel()
        return SyncServiceGrpc.newStub(channel).withCallCredentials(callCredentials)
    }

    suspend fun getSyncBlockingStub(): SyncServiceGrpc.SyncServiceBlockingStub {
        val channel = getChannel()
        return SyncServiceGrpc.newBlockingStub(channel).withCallCredentials(callCredentials)
    }

    suspend fun getMediaStub(): MediaServiceGrpc.MediaServiceStub {
        val channel = getChannel()
        return MediaServiceGrpc.newStub(channel).withCallCredentials(callCredentials)
    }

    suspend fun getMediaBlockingStub(): MediaServiceGrpc.MediaServiceBlockingStub {
        val channel = getChannel()
        return MediaServiceGrpc.newBlockingStub(channel).withCallCredentials(callCredentials)
    }

    fun shutdown() {
        currentChannel?.shutdown()
        currentChannel = null
        currentConfig = null
    }
}
