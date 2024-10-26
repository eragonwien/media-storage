namespace PictureStorageSync.MobileApp.Data.Repositories;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PictureStorageSync.MobileApp.Data.Entities;
using PictureStorageSync.MobileApp.Data.Interfaces;

internal sealed class UploadRepository(AppDbContext db) : IUploadRepository
{
    public IUnitOfWork UnitOfWork => db;

    public void Add(Upload upload) => db.Add(upload);

    public void AddRange(IEnumerable<Upload> uploads) => db.AddRange(uploads);

    public Task<Upload?> GetOneAsync(int id, CancellationToken cancellationToken = default) => db.Uploads.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public IQueryable<Upload> QueryUploads() => db.Uploads.AsQueryable();
}
