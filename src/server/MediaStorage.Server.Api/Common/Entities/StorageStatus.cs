using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediaStorage.Server.Api.Common.Entities;

public sealed class StorageStatus
{
	public int Id { get; set; }

	public required double AvailableFreeSpace { get; set; }

	public required double TotalSize { get; set; }

	public required DateTime Created { get; set; }

	internal sealed class EntityTypeConfiguration : IEntityTypeConfiguration<StorageStatus>
	{
		public void Configure(EntityTypeBuilder<StorageStatus> builder)
		{
			builder.ToTable("StorageStatuses");
			builder.HasKey(x => x.Id);

			builder.Property(x => x.Created)
				.HasConversion(
				x => DateTime.SpecifyKind(x, DateTimeKind.Utc), 
				x => DateTime.SpecifyKind(x, DateTimeKind.Utc));
		}
	}
}
