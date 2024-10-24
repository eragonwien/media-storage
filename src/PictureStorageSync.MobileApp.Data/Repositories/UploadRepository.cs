namespace PictureStorageSync.MobileApp.Data.Repositories;

using PictureStorageSync.MobileApp.Data.Entities;
using PictureStorageSync.MobileApp.Data.Interfaces;

internal sealed class UploadRepository(AppDbContext db) : IUploadRepository
{
    public IUnitOfWork UnitOfWork => db;

    public void Add(Upload upload) => db.Add(upload);
}
