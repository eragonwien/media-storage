namespace PictureStorageSync.MobileApp;

using System.Collections.ObjectModel;
using PictureStorageSync.MobileApp.Pages.Main;
using PictureStorageSync.MobileApp.Pages.Uploads;

internal static class Extensions
{
    internal static MauiAppBuilder AddPages(this MauiAppBuilder builder)
    {
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<MainPageViewModel>();
        builder.Services.AddTransient<UploadsPage>();
        builder.Services.AddTransient<UploadsPageViewModel>();

        return builder;
    }

    internal static void AddRange<T>(this ObservableCollection<T> collection, ICollection<T> items)
    {
        foreach (var item in items)
        {
            collection.Add(item);
        }
    }
}
