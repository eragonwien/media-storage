namespace MediaStorage.MobileApp.Components.Handlers;

public partial class BypassSelfSignedServerCertificateHttpClientHandler : HttpClientHandler
{
    public BypassSelfSignedServerCertificateHttpClientHandler()
    {
        this.ServerCertificateCustomValidationCallback = (_, _, _, _) => true;
    }
}
