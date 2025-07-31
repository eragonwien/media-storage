namespace PictureStorageSync.MobileApp.Pages.Uploads;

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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProgressPercentage))]
    private double progress;

    public int ProgressPercentage => Convert.ToInt32(Math.Ceiling(this.Progress * 100));

    internal void DisplayEntityLoaded()
    {
        this.Progress = 0.2;
    }

    internal void DisplayProcessStart()
    {
        this.State = UploadState.InProgress;
        this.Progress = 0.4;
    }

    internal void DisplayProcessCleanup()
    {
        this.Progress = 0.8;
    }

    internal void DisplayProcessCompleted()
    {
        this.State = UploadState.Completed;
        this.Progress = 1;
    }
}
