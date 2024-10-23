namespace PictureStorageSync.MobileApp;

using PictureStorageSync.MobileApp.Pages.Main;

internal static class Extensions
{
    internal static MauiAppBuilder AddPages(this MauiAppBuilder builder)
    {
        builder.Services
            .AddTransient<MainPage>()
            .AddTransient<MainPageViewModel>();

        return builder;
    }
}
