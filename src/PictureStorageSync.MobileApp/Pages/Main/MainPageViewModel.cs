namespace PictureStorageSync.MobileApp.Pages.Main;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using PictureStorageSync.MobileApp.Data.Entities;
using PictureStorageSync.MobileApp.Data.Interfaces;

public sealed partial class MainPageViewModel(IUploadRepository uploadRepository) : ObservableObject
{
    [ObservableProperty]
    private List<MainPageViewModelUpload> uploads = [];

    internal async Task OnNavigatedToAsync()
    {
        await uploadRepository.UnitOfWork.MigrateDatabaseAsync();

        await this.ReloadDataAsync();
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
                State = Data.Enums.UploadState.New,
            };

            uploadRepository.Add(upload);
        }

        await uploadRepository.UnitOfWork.SaveChangesAsync();

        await this.ReloadDataAsync();
    }

    private async Task ReloadDataAsync()
    {
        this.Uploads = await uploadRepository.QueryUploads()
            .Where(x => x.State == Data.Enums.UploadState.New || x.State == Data.Enums.UploadState.InProgress)
            .OrderByDescending(x => x.State)
            .ThenByDescending(x => x.Id)
            .Select(x => new MainPageViewModelUpload
            {
                Id = x.Id,
                Path = x.Path,
                ContentType = x.ContentType,
                FileName = x.FileName,
            })
            .ToListAsync();
    }
}

public sealed class MainPageViewModelUpload
{
    public required int Id { get; init; }

    public required string Path { get; init; }

    public required string FileName { get; init; }

    public required string ContentType { get; init; }
}
