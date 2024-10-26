namespace PictureStorageSync.MobileApp.Data.Interfaces;

using System.Threading;
using System.Threading.Tasks;
using PictureStorageSync.MobileApp.Data.Entities;
using PictureStorageSync.MobileApp.Data.Enums;

public interface IUploadRepository
{
    IUnitOfWork UnitOfWork { get; }

    void Add(Upload upload);

    Task<Upload?> GetUploadByStateAsync(UploadState state, CancellationToken cancellationToken = default);

    IQueryable<Upload> QueryUploads();
}
