namespace PictureStorageSync.MobileApp;

using System.Collections.ObjectModel;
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

    internal static void AddRange(this ObservableCollection<MainPageViewModelUpload> collection, ICollection<MainPageViewModelUpload> items)
    {
        foreach (var item in items)
        {
            collection.Add(item);
        }
    }
}
