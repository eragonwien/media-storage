using MediaStorage.Server.Api.Common.Entities;

namespace MediaStorage.Server.Api.Features.Storage.CalculateStorageStatus;

public interface ICalculateStorageStatusService
{
	Task<StorageStatus> CalculateAsync(CancellationToken cancellationToken = default);
}
