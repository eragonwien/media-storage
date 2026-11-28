package dev.eragonwien.mediastorage.data.remote

import android.content.Context
import dev.eragonwien.mediastorage.R
import java.security.KeyStore
import java.security.cert.CertificateFactory
import javax.net.ssl.SSLContext
import javax.net.ssl.SSLSocketFactory
import javax.net.ssl.TrustManagerFactory
import javax.net.ssl.X509TrustManager

object SslContextHelper {
    @Volatile
    private var cachedPair: Pair<SSLSocketFactory, X509TrustManager>? = null

    @Synchronized
    fun getSslSocketFactory(context: Context): Pair<SSLSocketFactory, X509TrustManager> {
        cachedPair?.let { return it }

        val certificateFactory = CertificateFactory.getInstance("X.509")
        val caCertificate = context.resources.openRawResource(R.raw.ca).use { inputStream ->
            certificateFactory.generateCertificate(inputStream)
        }

        // Initialize KeyStore containing our trusted local CA
        val keyStore = KeyStore.getInstance(KeyStore.getDefaultType()).apply {
            load(null, null)
            setCertificateEntry("mediastorage-local-ca", caCertificate)
        }

        // Initialize TrustManagerFactory with the KeyStore
        val trustManagerFactory = TrustManagerFactory.getInstance(TrustManagerFactory.getDefaultAlgorithm()).apply {
            init(keyStore)
        }

        val trustManager = trustManagerFactory.trustManagers.filterIsInstance<X509TrustManager>().first()

        val sslContext = SSLContext.getInstance("TLS").apply {
            init(null, arrayOf(trustManager), null)
        }

        val pair = Pair(sslContext.socketFactory, trustManager)
        cachedPair = pair
        return pair
    }
}
