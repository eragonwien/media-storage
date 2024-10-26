namespace PictureStorageSync.MobileApp.Data.Repositories;

using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PictureStorageSync.MobileApp.Data.Entities;
using PictureStorageSync.MobileApp.Data.Enums;
using PictureStorageSync.MobileApp.Data.Interfaces;

internal sealed class UploadRepository(AppDbContext db) : IUploadRepository
{
    public IUnitOfWork UnitOfWork => db;

    public void Add(Upload upload) => db.Add(upload);

    public Task<Upload?> GetUploadByStateAsync(UploadState state, CancellationToken cancellationToken = default)
        => this.QueryUploads()
            .OrderBy(x => x.Id)
            .FirstOrDefaultAsync(x => x.State == state, cancellationToken);

    public IQueryable<Upload> QueryUploads() => db.Uploads.AsQueryable();
}
