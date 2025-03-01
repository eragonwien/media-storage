using MediaStorage.Server.Data.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediaStorage.Server.Data.Entities;

public sealed class Category
{
	public int Id { get; set; }

	public required string Name { get; set; }

	public required CategoryType Type { get; set; }

	public ICollection<Upload>? Uploads { get; set; }

	public ICollection<MediaFile>? MediaFiles { get; set; }

	internal sealed class EntityTypeConfiguration : IEntityTypeConfiguration<Category>
	{
		public void Configure(EntityTypeBuilder<Category> builder)	
		{
			builder.ToTable("Categories");
			builder.HasKey(x => x.Id);

			builder.Property(x => x.Name).IsRequired();
			builder.Property(x => x.Type).IsRequired();

			builder.HasData(new Category { Id = 1, Name = "Documents", Type = CategoryType.Document });
			builder.HasData(new Category { Id = 2, Name = "Images", Type = CategoryType.Image });
			builder.HasData(new Category { Id = 3, Name = "Music", Type = CategoryType.Music });
			builder.HasData(new Category { Id = 4, Name = "Movies", Type = CategoryType.Video });
		}
	}
}
