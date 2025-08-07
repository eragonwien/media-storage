namespace MediaStorage.MobileApp;

using MediaStorage.MobileApp.Common.Clients;
using MediaStorage.MobileApp.Components.Pages.Media;
using MediaStorage.MobileApp.Components.Pages.Upload;
using MediaStorage.ServiceDefaults;
using Microsoft.Extensions.Logging;
using MudBlazor.Services;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts => fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular"));

        builder.AddServiceDefaults();
        builder.Services.AddMemoryCache();
        builder.Services.AddMudServices();
        builder.Services.AddMauiBlazorWebView();

        builder.Services.AddTransient<IUploadPageService, UploadPageService>();
        builder.Services.AddTransient<IMediaPageService, MediaPageService>();
        builder.Services.AddHttpClient<ApiClient>()
            .ConfigurePrimaryHttpMessageHandler(configureHandler =>
            {
                return new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true,
                };
            });

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
