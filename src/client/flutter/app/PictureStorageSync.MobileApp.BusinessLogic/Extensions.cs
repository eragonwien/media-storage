namespace PictureStorageSync.MobileApp.BusinessLogic;

using Microsoft.Extensions.DependencyInjection;
using PictureStorageSync.MobileApp.Data;

public static class Extensions
{
    public static IServiceCollection AddBusinessLayer(this IServiceCollection services, string directoryPath)
    {
        services.AddDataLayer(directoryPath);

        return services;
    }
}
