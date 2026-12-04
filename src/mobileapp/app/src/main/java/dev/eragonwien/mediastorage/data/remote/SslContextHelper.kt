package dev.eragonwien.mediastorage.data.remote

import android.content.Context
import dev.eragonwien.mediastorage.R
import java.security.KeyStore
import java.security.cert.CertificateFactory
import java.security.cert.X509Certificate
import javax.net.ssl.HostnameVerifier
import javax.net.ssl.HttpsURLConnection
import javax.net.ssl.SSLContext
import javax.net.ssl.SSLSocketFactory
import javax.net.ssl.TrustManagerFactory
import javax.net.ssl.X509TrustManager

object SslContextHelper {
    @Volatile
    private var cachedPair: Pair<SSLSocketFactory, X509TrustManager>? = null

    @Volatile
    private var cachedCaCert: X509Certificate? = null

    @Synchronized
    private fun loadCaCertificate(context: Context): X509Certificate {
        cachedCaCert?.let { return it }
        val certificateFactory = CertificateFactory.getInstance("X.509")
        val cert = context.resources.openRawResource(R.raw.ca).use { inputStream ->
            certificateFactory.generateCertificate(inputStream) as X509Certificate
        }
        cachedCaCert = cert
        return cert
    }

    @Synchronized
    fun getSslSocketFactory(context: Context): Pair<SSLSocketFactory, X509TrustManager> {
        cachedPair?.let { return it }

        val caCertificate = loadCaCertificate(context)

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

    /**
     * Verifies standard SAN/hostname match first, and falls back to verifying that the
     * peer leaf certificate is valid and signed by our pinned shared CA certificate.
     * This allows HTTPS to succeed when the backend runs on a dynamic LAN IP.
     */
    fun getHostnameVerifier(context: Context): HostnameVerifier {
        val defaultVerifier = HttpsURLConnection.getDefaultHostnameVerifier()
        val caCert = loadCaCertificate(context)

        return HostnameVerifier { hostname, session ->
            if (defaultVerifier.verify(hostname, session)) {
                return@HostnameVerifier true
            }
            try {
                val peerCert = session.peerCertificates.firstOrNull() as? X509Certificate ?: return@HostnameVerifier false
                peerCert.checkValidity()
                peerCert.verify(caCert.publicKey)
                true
            } catch (_: Exception) {
                false
            }
        }
    }
}
