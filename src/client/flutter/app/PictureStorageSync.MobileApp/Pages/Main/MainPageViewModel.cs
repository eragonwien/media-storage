namespace PictureStorageSync.MobileApp.Pages.Main;

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PictureStorageSync.MobileApp.Data.Entities;
using PictureStorageSync.MobileApp.Data.Interfaces;

public partial class MainPageViewModel(IUploadRepository uploadRepository) : ObservableObject, IDisposable
{
    private CancellationTokenSource cancellationTokenSource = new();
    private bool disposedValue;

    [ObservableProperty]
    private ObservableCollection<MainPageViewModelUpload> uploads = [];

    protected virtual void Dispose(bool disposing)
    {
        if (!this.disposedValue)
        {
            if (disposing)
            {
                this.cancellationTokenSource?.Dispose();
            }

            this.disposedValue = true;
        }
    }

    public void Dispose()
    {
        // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
        this.Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    internal async Task OnAppearingAsync()
    {
        this.cancellationTokenSource = new CancellationTokenSource();

        await uploadRepository.UnitOfWork.MigrateDatabaseAsync(this.cancellationTokenSource.Token);
        await this.CleanupDataAsync(this.cancellationTokenSource.Token);
    }

    internal void OnDisappearing() => this.cancellationTokenSource.Cancel();

    [RelayCommand]
    private async Task OnUploadButtonPressed()
    {
        var results = await FilePicker.Default.PickMultipleAsync();

        if (results == null)
        {
            return;
        }

        await this.SaveFileResultsAsync(results);

        await Shell.Current.GoToAsync(@"//Uploads", animate: true);
    }

    private async Task SaveFileResultsAsync(IEnumerable<FileResult> results)
    {
        var uploads = results
            .Select(x => new
            {
                x.FullPath,
                x.FileName,
                x.ContentType,
                Info = new FileInfo(x.FullPath),
            })
            .Select(x => new Upload
            {
                Path = x.FullPath,
                FileName = x.FileName,
                ContentType = x.ContentType,
                Size = x.Info.Length,
            })
            .ToImmutableList();

        uploadRepository.AddRange(uploads);
        await uploadRepository.UnitOfWork.SaveChangesAsync();
    }

    private Task CleanupDataAsync(CancellationToken cancellationToken = default) => uploadRepository.CleanupAsync(cancellationToken);
}
