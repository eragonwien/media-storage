namespace MediaStorage.Shared.Features.Storage.GetStorageOverview;

public sealed record GetStorageOverviewResponse(double TotalSize, double AvailableFreeSpace);