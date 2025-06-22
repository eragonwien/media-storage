using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MediaStorage.Server.Api;

internal sealed class MediaStorageDbContextDesignTimeDbContextFactory : IDesignTimeDbContextFactory<MediaStorageDbContext>
{
	public MediaStorageDbContext CreateDbContext(string[] args)
	{
		var optionsBuilder = new DbContextOptionsBuilder<MediaStorageDbContext>();
		optionsBuilder.UseSqlite("connection_string");

		return new MediaStorageDbContext(optionsBuilder.Options);
	}
}
