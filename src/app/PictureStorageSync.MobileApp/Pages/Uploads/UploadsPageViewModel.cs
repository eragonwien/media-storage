namespace PictureStorageSync.MobileApp.Pages.Uploads;

using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.EntityFrameworkCore;
using PictureStorageSync.MobileApp.Data.Interfaces;

public partial class UploadsPageViewModel(IUploadRepository uploadRepository) : ObservableObject
{
    [ObservableProperty]
    private ObservableCollection<UploadsPageViewModelUpload> uploads = [];

    internal async Task OnNavigatedToAsync(CancellationToken cancellationToken = default)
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
