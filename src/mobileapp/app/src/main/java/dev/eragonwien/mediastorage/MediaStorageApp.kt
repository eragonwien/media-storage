package dev.eragonwien.mediastorage

import android.app.Application
import dev.eragonwien.mediastorage.auth.GoogleAuthManager
import dev.eragonwien.mediastorage.data.local.AuthDataStore
import dev.eragonwien.mediastorage.data.local.MediaStorageDatabase
import dev.eragonwien.mediastorage.data.remote.GrpcClientProvider
import dev.eragonwien.mediastorage.discovery.NetworkDiscoveryManager

class MediaStorageApp : Application() {

    lateinit var database: MediaStorageDatabase
        private set

    lateinit var authDataStore: AuthDataStore
        private set

    lateinit var authManager: GoogleAuthManager
        private set

    lateinit var grpcClientProvider: GrpcClientProvider
        private set

    lateinit var discoveryManager: NetworkDiscoveryManager
        private set

    override fun onCreate() {
        super.onCreate()
        instance = this

        database = MediaStorageDatabase.getInstance(this)
        authDataStore = AuthDataStore(this)

        // Configured server client ID for Google Sign-In
        val serverClientId = getString(R.string.google_server_client_id)
        authManager = GoogleAuthManager(
            context = this,
            authDataStore = authDataStore,
            googleServerClientId = serverClientId
        )

        grpcClientProvider = GrpcClientProvider(
            authDataStore = authDataStore,
            tokenProvider = { authManager.getActiveToken() }
        )

        discoveryManager = NetworkDiscoveryManager(
            context = this,
            authDataStore = authDataStore
        )
    }

    override fun onTerminate() {
        super.onTerminate()
        grpcClientProvider.shutdown()
    }

    companion object {
        lateinit var instance: MediaStorageApp
            private set
    }
}
