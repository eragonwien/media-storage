namespace MediaStorage.Api.Common.Storage;

public class ConsistencyScanReport
{
    public DateTimeOffset ScannedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public int TotalFilesOnDisk { get; set; }
    public int TotalRecordsInDatabase { get; set; }
    public int ConsistentCount { get; set; }
    public int MissingOnDiskCount => MissingFiles.Count;
    public int OrphanOnDiskCount => OrphanFiles.Count;

    public double IntegrityScorePercent
    {
        get
        {
            var total = TotalFilesOnDisk + TotalRecordsInDatabase;
            if (total == 0) return 100.0;
            return Math.Round((double)(ConsistentCount * 2) / total * 100, 1);
        }
    }

    public List<DiskMediaFileItem> OrphanFiles { get; set; } = new();
    public List<MissingMediaItem> MissingFiles { get; set; } = new();
    public List<ConsistencyDiscrepancy> Discrepancies { get; set; } = new();
}

public class DiskMediaFileItem
{
    public required string FilePath { get; set; }
    public required string UserEmail { get; set; }
    public required string ContentHash { get; set; }
    public required string FileName { get; set; }
    public long FileSize { get; set; }
    public long InferredCreationDateUtc { get; set; }
    public required string RelativeStoragePath { get; set; }
}

public class MissingMediaItem
{
    public required string MediaId { get; set; }
    public required string UserEmail { get; set; }
    public required string FileName { get; set; }
    public required string ContentHash { get; set; }
    public required string ExpectedPath { get; set; }
}

public class ConsistencyDiscrepancy
{
    public required string ItemKey { get; set; }
    public required string Description { get; set; }
    public required string Severity { get; set; } // "Warning", "Error", "Info"
}

public interface IStorageRebuilder
{
    Task<int> RebuildAsync(string? customStorageRoot = null, IProgress<string>? progress = null, CancellationToken ct = default);
}

public interface IStorageConsistencyService : IStorageRebuilder
{
    Task<ConsistencyScanReport> ScanConsistencyAsync(CancellationToken ct = default);
    Task<int> RebuildIndexFromStorageAsync(string? customStorageRoot = null, IProgress<string>? progress = null, CancellationToken ct = default);
}
