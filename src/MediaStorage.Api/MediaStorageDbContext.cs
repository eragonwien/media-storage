namespace MediaStorage.Api;
using MediaStorage.Api.Common.Entities;
using Microsoft.EntityFrameworkCore;

public class MediaStorageDbContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<Upload> Uploads => this.Set<Upload>();

    public DbSet<MediaFile> MediaFiles => this.Set<MediaFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new Upload.EntityTypeConfiguration());
        modelBuilder.ApplyConfiguration(new MediaFile.EntityTypeConfiguration());
    }
}
