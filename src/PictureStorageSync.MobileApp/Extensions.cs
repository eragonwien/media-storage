namespace PictureStorageSync.MobileApp;

using System.Collections.ObjectModel;
using PictureStorageSync.MobileApp.Data.Enums;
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
        var lastEntry = collection.LastOrDefault(x => x.State is UploadState.New or UploadState.InProgress);

        var insertIndex = lastEntry != null ? collection.IndexOf(lastEntry) + 1 : 0;

        foreach (var item in items.Reverse())
        {
            collection.Insert(insertIndex, item);
        }
    }
}
