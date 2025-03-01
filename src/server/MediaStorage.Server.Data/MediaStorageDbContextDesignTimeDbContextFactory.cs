using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MediaStorage.Server.Data;

internal sealed class MediaStorageDbContextDesignTimeDbContextFactory : IDesignTimeDbContextFactory<MediaStorageDbContext>
{
	public MediaStorageDbContext CreateDbContext(string[] args)
	{
		var optionsBuilder = new DbContextOptionsBuilder<MediaStorageDbContext>();
		optionsBuilder.UseSqlite("connection_string");

		return new MediaStorageDbContext(optionsBuilder.Options);
	}
}
