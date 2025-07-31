namespace MediaStorage.Server.Api.Features.Storage.GetStorageOverview;

public sealed record GetStorageOverviewResponse(double TotalSize, double AvailableFreeSpace);