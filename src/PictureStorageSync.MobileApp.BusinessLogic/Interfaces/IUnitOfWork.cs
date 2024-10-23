namespace PictureStorageSync.MobileApp.BusinessLogic.Interfaces;

using System.Threading.Tasks;

public interface IUnitOfWork
{
    void Migrate();

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
