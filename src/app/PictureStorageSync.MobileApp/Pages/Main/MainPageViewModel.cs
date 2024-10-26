namespace PictureStorageSync.MobileApp.Pages.Main;

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using PictureStorageSync.MobileApp.Data.Entities;
using PictureStorageSync.MobileApp.Data.Enums;
using PictureStorageSync.MobileApp.Data.Interfaces;

public sealed partial class MainPageViewModel(IUploadRepository uploadRepository) : ObservableObject
{
    [ObservableProperty]
    private ObservableCollection<MainPageViewModelUpload> uploads = [];

    internal async Task OnNavigatedToAsync(CancellationToken cancellationToken = default)
    {
        await uploadRepository.UnitOfWork.MigrateDatabaseAsync(cancellationToken);

        await this.CleanupDataAsync(cancellationToken);
        await this.ReloadDataAsync(cancellationToken);
    }

    internal async Task OnAppearingAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var upload = await this.ProcessUploadAsync(cancellationToken);

                if (upload == null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
                    continue;
                }
            }
        }
        catch (TaskCanceledException)
        {
        }
    }

    [RelayCommand]
    private async Task OnUploadButtonPressed()
    {
        var results = await FilePicker.Default.PickMultipleAsync();

        if (results == null)
        {
            return;
        }

        await this.SaveFileResultsAsync(results);
        await this.ReloadDataAsync();
    }

    private async Task SaveFileResultsAsync(IEnumerable<FileResult> results)
    {
        var uploads = results
            .Select(x => new Upload
            {
                Path = x.FullPath,
                FileName = x.FileName,
                ContentType = x.ContentType,
                State = UploadState.New,
            })
            .ToImmutableList();

        uploadRepository.AddRange(uploads);
        await uploadRepository.UnitOfWork.SaveChangesAsync();
    }

    private async Task ReloadDataAsync(CancellationToken cancellationToken = default)
    {
        var uploads = await uploadRepository.QueryUploads()
            .OrderBy(x => x.State)
            .ThenByDescending(x => x.Id)
            .Select(x => new MainPageViewModelUpload
            {
                Id = x.Id,
                FileName = x.FileName,
                ContentType = x.ContentType,
                State = x.State,
            })
            .ToListAsync(cancellationToken);

        this.Uploads.Clear();
        this.Uploads.AddRange(uploads);
    }

    private Task CleanupDataAsync(CancellationToken cancellationToken = default) => uploadRepository.CleanupAsync(cancellationToken);

    private async Task<Upload?> ProcessUploadAsync(CancellationToken cancellationToken = default)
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

        upload.State = UploadState.InProgress;
        await uploadRepository.UnitOfWork.SaveChangesAsync(cancellationToken);

        this.DisplayUploadInProgress(dto);

        // TODO: upload to server
        await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);

        upload.SetCompleted();
        await uploadRepository.UnitOfWork.SaveChangesAsync(cancellationToken);

        this.DisplayUploadCompleted(dto);

        return upload;
    }

    private void DisplayUploadInProgress(MainPageViewModelUpload upload)
    {
        upload.State = UploadState.InProgress;
    }

    private void DisplayUploadCompleted(MainPageViewModelUpload upload)
    {
        upload.State = UploadState.Completed;

        // Move completed upload under the last pending entry.
        this.Uploads.Remove(upload);
        var lastPending = this.Uploads.LastOrDefault(x => x.State is UploadState.New or UploadState.InProgress);
        this.Uploads.Insert(lastPending != null ? this.Uploads.IndexOf(lastPending) + 1 : 0, upload);
    }
}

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
}
