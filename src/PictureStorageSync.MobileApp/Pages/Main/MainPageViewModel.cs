namespace PictureStorageSync.MobileApp.Pages.Main;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PictureStorageSync.MobileApp.BusinessLogic.Interfaces.Repositories;
using PictureStorageSync.MobileApp.Data;

public sealed partial class MainPageViewModel(IUploadRepository uploadRepository) : ObservableObject
{
    internal void OnNavigatedTo() => uploadRepository.UnitOfWork.Migrate();

    [RelayCommand]
    private async Task OnUploadButtonPressed()
    {
        try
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
        }
        catch (Exception ex)
        {
            // The user canceled or something went wrong
        }
    }
}
