namespace MediaStorage.Api.Features.Storage.GetStorageOverview;

public sealed record GetStorageOverviewResponse(double TotalSize, double AvailableFreeSpace);