namespace MediaStorage.Api.Common.Storage;

public interface IStorageManager
{
    string ResolveUserMediaPath(string userEmail, long creationDateUtc, string contentHash, string fileName);
    string ResolveUserThumbnailPath(string userEmail, int targetSize, string contentHash);
    string GetAbsolutePath(string relativePath);
    string GetRelativePath(string fullPath);
    (long totalBytes, long freeBytes) GetStorageCapacity();
    string SanitizeEmailForPath(string email);
}
