namespace PictureStorageSync.MobileApp.Data;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PictureStorageSync.MobileApp.Data.Interfaces;
using PictureStorageSync.MobileApp.Data.Repositories;

public static class Extensions
{
    public static IServiceCollection AddDataLayer(this IServiceCollection services, string directoryPath)
    {
        services.AddDbContext<AppDbContext>(x => x.UseSqlite($"Data Source={Path.Combine(directoryPath, AppDbContext.FileName)}"));
        services.AddScoped<IUploadRepository, UploadRepository>();

        return services;
    }
}
