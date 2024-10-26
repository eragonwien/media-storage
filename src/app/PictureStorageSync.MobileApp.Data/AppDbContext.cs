namespace PictureStorageSync.MobileApp.Data;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PictureStorageSync.MobileApp.Data.Entities;
using PictureStorageSync.MobileApp.Data.Interfaces;

public sealed class AppDbContext(DbContextOptions options) : DbContext(options), IUnitOfWork
{
    public const string FileName = "app.db";

    public DbSet<Upload> Uploads { get; set; }

    public Task MigrateDatabaseAsync(CancellationToken cancellationToken = default) => this.Database.MigrateAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new Upload.EntityTypeConfiguration());
    }
}
