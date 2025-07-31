namespace PictureStorageSync.MobileApp.Data.Interfaces;

using System.Threading;
using System.Threading.Tasks;
using PictureStorageSync.MobileApp.Data.Entities;

public interface IUploadRepository
{
    IUnitOfWork UnitOfWork { get; }

    void Add(Upload upload);

    void AddRange(IEnumerable<Upload> uploads);

    Task<Upload?> GetOneAsync(int id, CancellationToken cancellationToken = default);

    IQueryable<Upload> QueryUploads();

    Task CleanupAsync(CancellationToken cancellationToken = default);
}
