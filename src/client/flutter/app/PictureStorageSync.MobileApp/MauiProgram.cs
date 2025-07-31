namespace PictureStorageSync.MobileApp;

using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using PictureStorageSync.MobileApp.BusinessLogic;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                fonts.AddFont("MaterialIcons-Regular.ttf", "MaterialIcons");
            })
            .AddPages();

        builder.Services.AddBusinessLayer(FileSystem.AppDataDirectory);

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
