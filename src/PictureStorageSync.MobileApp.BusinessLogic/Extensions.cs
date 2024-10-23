namespace PictureStorageSync.MobileApp.BusinessLogic;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PictureStorageSync.MobileApp.Data;

public static class Extensions
{
    public static IServiceCollection AddBusinessLayer(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDataLayer(configuration);

        return services;
    }
}
