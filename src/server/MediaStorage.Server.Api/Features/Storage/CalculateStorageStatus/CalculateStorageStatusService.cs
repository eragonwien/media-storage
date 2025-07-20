using MediaStorage.Server.Api.Common.Entities;

namespace MediaStorage.Server.Api.Features.Storage.CalculateStorageStatus;

public sealed class CalculateStorageStatusService(
	MediaStorageDbContext db,
	TimeProvider timeProvider,
	IConfiguration configuration)
	: ICalculateStorageStatusService
{
	private MediaStorageDbContext Db { get; } = db;

	private TimeProvider TimeProvider { get; } = timeProvider;

	private IConfiguration Configuration { get; } = configuration;

	public async Task<StorageStatus> CalculateAsync(CancellationToken cancellationToken = default)
	{
		var driveInfo = new DriveInfo(Path.GetPathRoot(this.Configuration.MediaFileBaseDirectory())!);

		var status = new StorageStatus
		{
			TotalSize = driveInfo.TotalSize,
			AvailableFreeSpace = driveInfo.AvailableFreeSpace,
			Created = this.TimeProvider.GetUtcNow().UtcDateTime,
		};

		this.Db.StorageStatuses.Add(status);
		await this.Db.SaveChangesAsync(cancellationToken);

		return status;
	}
}
