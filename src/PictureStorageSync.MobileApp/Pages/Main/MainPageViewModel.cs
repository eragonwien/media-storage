namespace PictureStorageSync.MobileApp.Pages.Main;

using System.Collections.ObjectModel;
using System.Collections.Specialized;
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

    public NotifyCollectionChangedEventHandler? UploadsCollectionChanged { get; set; }

    internal async Task OnNavigatedToAsync(CancellationToken cancellationToken = default)
    {
        await uploadRepository.UnitOfWork.MigrateDatabaseAsync(cancellationToken);

        await this.ReloadDataAsync();

        this.Uploads.CollectionChanged += this.UploadsCollectionChanged;
    }

    internal async Task OnAppearingAsync(CancellationToken cancellationToken = default)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var upload = await this.ProcessUploadAsync(cancellationToken);

            if (upload == null)
            {
                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
                continue;
            }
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

        foreach (var result in results)
        {
            var upload = new Upload
            {
                Path = result.FullPath,
                FileName = result.FileName,
                ContentType = result.ContentType,
                State = UploadState.New,
            };

            uploadRepository.Add(upload);
            await uploadRepository.UnitOfWork.SaveChangesAsync();

            this.Uploads.Insert(
                0,
                new MainPageViewModelUpload
                {
                    Id = upload.Id,
                    FileName = upload.FileName,
                    ContentType = upload.ContentType,
                    State = upload.State,
                });
        }

    }

    private async Task ReloadDataAsync()
    {
        var uploads = await uploadRepository.QueryUploads()
            .OrderByDescending(x => x.Id)
            .Select(x => new MainPageViewModelUpload
            {
                Id = x.Id,
                FileName = x.FileName,
                ContentType = x.ContentType,
                State = x.State,
            })
            .ToListAsync();

        this.Uploads.Clear();

        foreach (var upload in uploads)
        {
            this.Uploads.Add(upload);
        }
    }

    private async Task<Upload?> ProcessUploadAsync(CancellationToken cancellationToken)
    {
        var upload = await uploadRepository.GetUploadByStateAsync(UploadState.New, cancellationToken);

        if (upload == null)
        {
            return upload;
        }

        upload.State = UploadState.InProgress;
        await uploadRepository.UnitOfWork.SaveChangesAsync(cancellationToken);

        this.UpdateUploadInProgress(upload);

        // TODO: upload to server
        await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);

        upload.State = UploadState.Completed;
        await uploadRepository.UnitOfWork.SaveChangesAsync(cancellationToken);

        this.UpdateUploadCompleted(upload);

        return upload;
    }

    private void UpdateUploadInProgress(Upload upload)
    {
        var dto = this.Uploads.SingleOrDefault(x => x.Id == upload.Id);

        if (dto == null)
        {
            return;
        }

        dto.State = UploadState.InProgress;
    }

    private void UpdateUploadCompleted(Upload upload)
    {
        var dto = this.Uploads.SingleOrDefault(x => x.Id == upload.Id);

        if (dto == null)
        {
            return;
        }

        dto.State = UploadState.Completed;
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
