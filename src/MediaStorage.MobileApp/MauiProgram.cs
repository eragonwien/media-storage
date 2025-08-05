namespace MediaStorage.MobileApp;

using MediaStorage.MobileApp.Components.Pages.Media;
using MediaStorage.MobileApp.Components.Pages.Upload;
using MediaStorage.MobileApp.Platforms.Android;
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

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

#if ANDROID
        builder.Services.AddHttpClient("api").ConfigurePrimaryHttpMessageHandler(() => new BypassAndroidSslCheckHttpClientHandler());
#else
        builder.Services.AddHttpClient("api").ConfigurePrimaryHttpMessageHandler(() => new BypassSslCheckHttpClientHandler());
#endif

        return builder.Build();
    }
}
