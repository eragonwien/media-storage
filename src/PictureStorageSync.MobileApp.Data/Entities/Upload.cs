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

    public required UploadState State { get; set; }

    public DateTime Created { get; private set; }

    public int TimeToLiveDays { get; private set; } = 30;

    internal sealed class EntityTypeConfiguration : IEntityTypeConfiguration<Upload>
    {
        public void Configure(EntityTypeBuilder<Upload> builder)
        {
            builder.ToTable("Uploads");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Created)
                .HasValueGenerator<DateTimeValueGenerator>()
                .ValueGeneratedOnAdd();
        }
    }
}
