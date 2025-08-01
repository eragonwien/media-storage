namespace MediaStorage.Api;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<MediaStorageDbContext>
{
    public MediaStorageDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<MediaStorageDbContext>();
        optionsBuilder.UseSqlite("connection_string");

        return new MediaStorageDbContext(optionsBuilder.Options);
    }
}
