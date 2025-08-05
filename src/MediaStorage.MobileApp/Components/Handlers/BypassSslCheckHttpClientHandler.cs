namespace MediaStorage.MobileApp.Components.Handlers;

public partial class BypassSslCheckHttpClientHandler : HttpClientHandler
{
    public BypassSslCheckHttpClientHandler()
    {
        this.ServerCertificateCustomValidationCallback = (_, _, _, _) => true;
    }
}
