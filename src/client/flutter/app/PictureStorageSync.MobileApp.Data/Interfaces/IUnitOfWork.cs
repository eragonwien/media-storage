namespace PictureStorageSync.MobileApp.Data.Interfaces;

using System.Threading.Tasks;

public interface IUnitOfWork
{
    Task MigrateDatabaseAsync(CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
