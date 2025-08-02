namespace MediaStorage.MobileApp.Components.Handlers;

public class DevHttpClientHandler : HttpClientHandler
{
    public DevHttpClientHandler()
    {
        this.ServerCertificateCustomValidationCallback = (_, _, _, _) => true;
    }
}
