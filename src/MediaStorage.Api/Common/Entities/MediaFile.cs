namespace MediaStorage.Api.Common.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public sealed class MediaFile
{
    public int Id { get; set; }

    public required string Path { get; set; }

    public required string Hash { get; init; }

    public required string FileName { get; init; }

    public required string Extension { get; init; }

    public required string ContentType { get; init; }

    public double Size { get; set; }

    public int CategoryId { get; set; }

    public Category? Category { get; set; }

    public required DateTime Created { get; set; }

    internal sealed class EntityTypeConfiguration : IEntityTypeConfiguration<MediaFile>
    {
        public void Configure(EntityTypeBuilder<MediaFile> builder)
        {
            builder.ToTable("MediaFiles");
            builder.HasKey(x => x.Id);
            builder.HasAlternateKey(x => x.Hash);

            builder.Property(x => x.Path).IsRequired();
            builder.Property(x => x.Hash).IsRequired();
            builder.Property(x => x.FileName).IsRequired();
            builder.Property(x => x.Extension).IsRequired();
            builder.Property(x => x.CategoryId).IsRequired();
            builder.Property(x => x.Created).IsRequired();

            builder.HasOne(x => x.Category)
                .WithMany(x => x.MediaFiles!)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Property(x => x.Created)
                .HasConversion(x => x.ToUniversalTime(), x => DateTime.SpecifyKind(x, DateTimeKind.Utc));
        }
    }
}
