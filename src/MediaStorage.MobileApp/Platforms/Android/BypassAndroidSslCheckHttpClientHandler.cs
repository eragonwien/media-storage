namespace MediaStorage.MobileApp.Platforms.Android;

using Java.Security.Cert;
using Javax.Net.Ssl;

// This can go in a new class file, for example, InsecureHttpsClientHandler.cs
#if ANDROID
public class BypassAndroidSslCheckHttpClientHandler : Xamarin.Android.Net.AndroidMessageHandler
{
    protected override IHostnameVerifier? GetSSLHostnameVerifier(HttpsURLConnection connection) => new BypassHostnameVerifier();

    protected override SSLSocketFactory? ConfigureCustomSSLSocketFactory(HttpsURLConnection connection)
    {
        var trustAllCerts = new[] { new X509TrustManager() };
        var sslContext = SSLContext.GetInstance("TLS");

        sslContext?.Init(null, trustAllCerts, new Java.Security.SecureRandom());

        return sslContext?.SocketFactory;
    }

    private class BypassHostnameVerifier : Java.Lang.Object, IHostnameVerifier
    {
        public bool Verify(string? hostname, ISSLSession? session) => true;
    }

    private class X509TrustManager : Java.Lang.Object, IX509TrustManager
    {
        public void CheckClientTrusted(X509Certificate[]? chain, string? authType) { }

        public void CheckServerTrusted(X509Certificate[]? chain, string? authType) { }

        public X509Certificate[]? GetAcceptedIssuers() => [];
    }
}
#endif
