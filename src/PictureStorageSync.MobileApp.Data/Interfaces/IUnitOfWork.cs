namespace PictureStorageSync.MobileApp.Data.Interfaces;

using System.Threading.Tasks;

public interface IUnitOfWork
{
    void MigrateDatabase();

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
