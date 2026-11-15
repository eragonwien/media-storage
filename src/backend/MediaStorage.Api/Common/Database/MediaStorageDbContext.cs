using Microsoft.EntityFrameworkCore;
using MediaStorage.Api.Common.Database.Entities;

namespace MediaStorage.Api.Common.Database;

public class MediaStorageDbContext : DbContext
{
    public MediaStorageDbContext(DbContextOptions<MediaStorageDbContext> options)
        : base(options)
    {
    }

    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<DeviceEntity> Devices => Set<DeviceEntity>();
    public DbSet<MediaEntity> MediaFiles => Set<MediaEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Users
        modelBuilder.Entity<UserEntity>(entity =>
        {
            entity.HasKey(e => e.UserId);
            entity.Property(e => e.Email).IsRequired();
            entity.HasIndex(e => e.Email).IsUnique();
        });

        // Devices
        modelBuilder.Entity<DeviceEntity>(entity =>
        {
            entity.HasKey(e => e.DeviceId);
            entity.Property(e => e.DeviceName).IsRequired();
            entity.HasOne(e => e.User)
                  .WithMany(u => u.Devices)
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => e.UserId);
        });

        // MediaFiles
        modelBuilder.Entity<MediaEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ContentHash).IsRequired();
            entity.Property(e => e.FileName).IsRequired();
            entity.Property(e => e.MimeType).IsRequired();
            entity.Property(e => e.RelativeStoragePath).IsRequired();

            // Scoped deduplication per user
            entity.HasIndex(e => new { e.UserId, e.ContentHash })
                  .IsUnique()
                  .HasDatabaseName("UQ_User_ContentHash");

            // Efficient query by creation date for gallery
            entity.HasIndex(e => new { e.UserId, e.CreationDateUtc })
                  .HasDatabaseName("IX_MediaFiles_User_CreationDate");

            entity.HasIndex(e => e.UserEmail)
                  .HasDatabaseName("IX_MediaFiles_UserEmail");

            entity.HasOne(e => e.User)
                  .WithMany(u => u.MediaFiles)
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Device)
                  .WithMany(d => d.MediaFiles)
                  .HasForeignKey(e => e.DeviceId)
                  .OnDelete(DeleteBehavior.SetNull)
                  .IsRequired(false);
        });
    }
}
