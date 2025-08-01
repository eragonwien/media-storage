namespace MediaStorage.Api.Common.Entities;
using MediaStorage.Api.Common.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.ComponentModel.DataAnnotations.Schema;

public sealed class Upload
{
    public int Id { get; set; }

    public required Guid Guid { get; init; }

    public required string Path { get; init; }

    public required string OriginalPath { get; init; }

    public required string Hash { get; init; }

    public required string FileName { get; init; }

    public required string Extension { get; init; }

    public string? ContentType { get; set; }

    public double Size { get; set; }

    public int CategoryId { get; set; }

    public Category? Category { get; set; }

    public int? MediaFileId { get; set; }

    public MediaFile? MediaFile { get; set; }

    public required UploadState State { get; set; }

    public required DateTime Created { get; set; }

    public DateTime? Modified { get; set; }

    [NotMapped]
    public bool IsCompleted => this.State == UploadState.Completed || this.State == UploadState.Duplication;

    internal sealed class EntityTypeConfiguration : IEntityTypeConfiguration<Upload>
    {
        public void Configure(EntityTypeBuilder<Upload> builder)
        {
            builder.ToTable("Uploads");
            builder.HasKey(x => x.Id);
            builder.HasAlternateKey(x => x.Guid);

            builder.Property(x => x.Path).IsRequired();
            builder.Property(x => x.OriginalPath).IsRequired();
            builder.Property(x => x.Hash).IsRequired();
            builder.Property(x => x.FileName).IsRequired();
            builder.Property(x => x.Extension).IsRequired();
            builder.Property(x => x.CategoryId).IsRequired();
            builder.Property(x => x.State).IsRequired();
            builder.Property(x => x.Created).IsRequired();

            builder.HasOne(x => x.Category)
                .WithMany(x => x.Uploads!)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.MediaFile)
                .WithMany()
                .HasForeignKey(x => x.MediaFileId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Property(x => x.Created)
                .HasConversion(x => x.ToUniversalTime(), x => DateTime.SpecifyKind(x, DateTimeKind.Utc));

            builder.Property(x => x.Modified)
                .HasConversion(x => x.HasValue ? x.Value.ToUniversalTime() : (DateTime?)null, x => x.HasValue ? DateTime.SpecifyKind(x.Value, DateTimeKind.Utc) : null);
        }
    }
}
