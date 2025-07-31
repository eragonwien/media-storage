namespace PictureStorageSync.MobileApp.Data.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PictureStorageSync.MobileApp.Data.Enums;
using PictureStorageSync.MobileApp.Data.Generators;

public sealed class Upload
{
    public int Id { get; private set; }

    public required string Path { get; init; }

    public required string FileName { get; init; }

    public required string ContentType { get; init; }

    public required double Size { get; init; }

    public UploadState State { get; private set; } = UploadState.New;

    public DateTime Created { get; private set; }

    public DateTime Expired { get; private set; }

    public DateTime? Completed { get; set; }

    public void SetInProgress() => this.State = UploadState.InProgress;

    public void SetCompleted()
    {
        this.State = UploadState.Completed;
        this.Completed = DateTime.UtcNow;
    }

    internal sealed class EntityTypeConfiguration : IEntityTypeConfiguration<Upload>
    {
        public void Configure(EntityTypeBuilder<Upload> builder)
        {
            builder.ToTable("Uploads");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Created)
                .HasValueGenerator<DateTimeValueGenerator>()
                .ValueGeneratedOnAdd();

            builder.Property(x => x.Expired)
                .HasValueGenerator<ExpirationDateValueGenerator>()
                .ValueGeneratedOnAdd();
        }
    }
}
