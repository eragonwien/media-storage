namespace PictureStorageSync.MobileApp.Pages.Uploads;

using System;
using CommunityToolkit.Mvvm.ComponentModel;
using PictureStorageSync.MobileApp.Data.Enums;

public partial class UploadsPageViewModelUpload : ObservableObject
{
    [ObservableProperty]
    private int id;

    [ObservableProperty]
    private string? fileName;

    [ObservableProperty]
    private string? contentType;

    [ObservableProperty]
    private double size;

    [ObservableProperty]
    private UploadState state;

    [ObservableProperty]
    private string? path;
}
