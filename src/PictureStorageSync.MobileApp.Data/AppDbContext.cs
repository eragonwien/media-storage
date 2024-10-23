namespace PictureStorageSync.MobileApp.Data;
using Microsoft.EntityFrameworkCore;

public sealed class AppDbContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<Upload> Uploads { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new Upload.EntityTypeConfiguration());
    }
}
