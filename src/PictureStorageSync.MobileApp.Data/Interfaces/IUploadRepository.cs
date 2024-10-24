namespace PictureStorageSync.MobileApp.Data.Interfaces;

using PictureStorageSync.MobileApp.Data.Entities;

public interface IUploadRepository
{
    IUnitOfWork UnitOfWork { get; }

    void Add(Upload upload);

    IQueryable<Upload> QueryUploads();
}
