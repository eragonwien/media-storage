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

public partial class UploadsPageViewModel(IUploadRepository uploadRepository) : ObservableObject
{
    [ObservableProperty]
    private ObservableCollection<UploadsPageViewModelUpload> uploads = [];

    internal async Task OnNavigatedToAsync(CancellationToken cancellationToken = default)
    {
        await this.LoadDataAsync(uploadRepository, cancellationToken);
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
                State = UploadState.New,
            })
            .ToImmutableList();

        uploadRepository.AddRange(uploads);
        await uploadRepository.UnitOfWork.SaveChangesAsync();
    }

    private async Task LoadDataAsync(IUploadRepository uploadRepository, CancellationToken cancellationToken)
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
            })
            .ToListAsync(cancellationToken);

        this.Uploads.Clear();
        this.Uploads.AddRange(uploads);
    }
}
