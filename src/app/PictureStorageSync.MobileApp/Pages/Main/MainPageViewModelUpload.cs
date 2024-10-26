namespace PictureStorageSync.MobileApp.Pages.Main;
using CommunityToolkit.Mvvm.ComponentModel;
using PictureStorageSync.MobileApp.Data.Enums;

public partial class MainPageViewModelUpload : ObservableObject
{
    [ObservableProperty]
    private int id;

    [ObservableProperty]
    private string? fileName;

    [ObservableProperty]
    private string? contentType;

    [ObservableProperty]
    private UploadState state;

    [ObservableProperty]
    private string? path;
}
