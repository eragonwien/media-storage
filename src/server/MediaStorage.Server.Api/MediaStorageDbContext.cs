using MediaStorage.Server.Api.Common.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediaStorage.Server.Api;
public class MediaStorageDbContext(DbContextOptions options) : DbContext(options)
{
	public DbSet<Category> Categories { get; set; }

	public DbSet<Upload> Uploads { get; set; }

	public DbSet<MediaFile> MediaFiles { get; set; }

	public DbSet<StorageStatus> StorageStatuses { get; set; }

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.ApplyConfiguration(new Category.EntityTypeConfiguration());
		modelBuilder.ApplyConfiguration(new Upload.EntityTypeConfiguration());
		modelBuilder.ApplyConfiguration(new MediaFile.EntityTypeConfiguration());
		modelBuilder.ApplyConfiguration(new StorageStatus.EntityTypeConfiguration());
	}
}
