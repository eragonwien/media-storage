namespace MediaStorage.Api.Common.Entities;
using MediaStorage.Api.Common.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public sealed class Category
{
    public int Id { get; set; }

    public required CategoryType Type { get; set; }

    public required DateTime Created { get; set; }

    public ICollection<Upload>? Uploads { get; set; }

    public ICollection<MediaFile>? MediaFiles { get; set; }

    public bool HasThumbnailSupport() => this.Type == CategoryType.Image || this.Type == CategoryType.Video;

    internal sealed class EntityTypeConfiguration : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> builder)
        {
            builder.ToTable("Categories");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Type).IsRequired();
            builder.Property(x => x.Created).IsRequired();

            builder.Property(x => x.Created)
                .HasConversion(x => x.ToUniversalTime(), x => DateTime.SpecifyKind(x, DateTimeKind.Utc));
        }
    }
}
