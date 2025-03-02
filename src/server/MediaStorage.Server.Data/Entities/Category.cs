using MediaStorage.Server.Data.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediaStorage.Server.Data.Entities;

public sealed class Category
{
	public int Id { get; set; }

	public required CategoryType Type { get; set; }

	public required DateTime Created { get; set; }

	public DateTime? Modified { get; set; }

	public ICollection<Upload>? Uploads { get; set; }

	public ICollection<MediaFile>? MediaFiles { get; set; }

	internal sealed class EntityTypeConfiguration : IEntityTypeConfiguration<Category>
	{
		public void Configure(EntityTypeBuilder<Category> builder)	
		{
			builder.ToTable("Categories");
			builder.HasKey(x => x.Id);

			builder.Property(x => x.Type).IsRequired();

			builder.HasData(new Category { Id = 1, Type = CategoryType.Document, Created = DateTime.UtcNow });
			builder.HasData(new Category { Id = 2, Type = CategoryType.Image, Created = DateTime.UtcNow });
			builder.HasData(new Category { Id = 3, Type = CategoryType.Audio, Created = DateTime.UtcNow });
			builder.HasData(new Category { Id = 4, Type = CategoryType.Video, Created = DateTime.UtcNow });
			builder.HasData(new Category { Id = 5, Type = CategoryType.Other, Created = DateTime.UtcNow });
		}
	}
}
