namespace MediaStorage.Api;
using MediaStorage.Api.Common.Entities;
using Microsoft.EntityFrameworkCore;

public class MediaStorageDbContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<Category> Categories => this.Set<Category>();

    public DbSet<Upload> Uploads => this.Set<Upload>();

    public DbSet<MediaFile> MediaFiles => this.Set<MediaFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new Category.EntityTypeConfiguration());
        modelBuilder.ApplyConfiguration(new Upload.EntityTypeConfiguration());
        modelBuilder.ApplyConfiguration(new MediaFile.EntityTypeConfiguration());
    }
}
