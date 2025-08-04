namespace MediaStorage.MobileApp;

using MediaStorage.MobileApp.Components.Handlers;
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
        builder.Services.AddMudServices();
        builder.Services.AddMauiBlazorWebView();

        builder.Services.AddTransient<IUploadPageService, UploadPageService>();
        builder.Services.AddTransient<IMediaPageService, MediaPageService>();
        builder.Services.AddHttpClient("api").ConfigurePrimaryHttpMessageHandler(() => new BypassSelfSignedServerCertificateHttpClientHandler());

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
