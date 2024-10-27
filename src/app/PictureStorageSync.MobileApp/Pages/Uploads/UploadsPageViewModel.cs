namespace PictureStorageSync.MobileApp.Pages.Uploads;

using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using PictureStorageSync.MobileApp.Data.Entities;
using PictureStorageSync.MobileApp.Data.Enums;
using PictureStorageSync.MobileApp.Data.Interfaces;

public partial class UploadsPageViewModel(IUploadRepository uploadRepository) : ObservableObject, IDisposable
{
    private CancellationTokenSource cancellationTokenSource = new();
    private bool disposedValue;

    [ObservableProperty]
    private ObservableCollection<UploadsPageViewModelUpload> uploads = [];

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

        await this.LoadDataAsync(this.cancellationTokenSource.Token);
        await this.CleanupAsync(uploadRepository, this.cancellationTokenSource.Token);

        while (!this.cancellationTokenSource.IsCancellationRequested)
        {
            var upload = await this.ProcessUploadAsync(this.cancellationTokenSource.Token);

            if (upload == null)
            {
                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }
    }

    internal void OnDisappearing()
    {
        this.cancellationTokenSource.Cancel();
    }

    [RelayCommand]
    private async Task OnUploadButtonPressed()
    {
        var options = new PickOptions { FileTypes = FilePickerFileType.Images };

        var results = await FilePicker.Default.PickMultipleAsync(options);

        if (results == null)
        {
            return;
        }

        await this.SaveFileResultsAsync(results);
        await this.LoadDataAsync();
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

    private async Task LoadDataAsync(CancellationToken cancellationToken = default)
    {
        var uploads = await uploadRepository.QueryUploads()
            .OrderBy(x => x.State)
            .ThenByDescending(x => x.Id)
            .Select(x => new UploadsPageViewModelUpload
            {
                Id = x.Id,
                FileName = x.FileName,
                ContentType = x.ContentType,
                State = x.State,
                Path = x.Path,
                Size = x.Size / 1000000,
                Progress = x.State == UploadState.Completed ? 1 : 0,
            })
            .ToListAsync(cancellationToken);

        this.Uploads.Clear();
        this.Uploads.AddRange(uploads);
    }

    private async Task CleanupAsync(IUploadRepository uploadRepository, CancellationToken cancellationToken = default) => await uploadRepository.CleanupAsync(cancellationToken);

    private async Task<Upload?> ProcessUploadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var dto = this.Uploads.FirstOrDefault(x => x.State is UploadState.New or UploadState.InProgress);

            if (dto == null)
            {
                return null;
            }

            var upload = await uploadRepository.GetOneAsync(dto.Id, cancellationToken);

            if (upload == null)
            {
                return null;
            }

            dto.DisplayProcessStart();

            upload.SetInProgress();
            await uploadRepository.UnitOfWork.SaveChangesAsync(cancellationToken);
            dto.DisplayProcessStart();

            // TODO: upload to server
            await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);

            dto.DisplayProcessCleanup();
            upload.SetCompleted();
            await uploadRepository.UnitOfWork.SaveChangesAsync(cancellationToken);

            dto.DisplayProcessCompleted();

            return upload;
        }
        catch (TaskCanceledException)
        {
            return null;
        }
    }
}
