namespace PictureStorageSync.MobileApp.BusinessLogic.Interfaces.Repositories;

using PictureStorageSync.MobileApp.Data;

public interface IUploadRepository
{
    IUnitOfWork UnitOfWork { get; }

    void Add(Upload upload);
}
