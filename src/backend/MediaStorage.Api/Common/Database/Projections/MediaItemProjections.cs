using System.Linq.Expressions;
using MediaStorage.Api.Common.Database.Entities;
using MediaStorage.Shared.Contracts.Admin;

namespace MediaStorage.Api.Common.Database.Projections;

internal static class MediaItemProjections
{
    public static readonly Expression<Func<MediaEntity, MediaItemDto>> ToDto = m => new MediaItemDto
    {
        Id = m.Id,
        UserId = m.UserId,
        UserEmail = m.UserEmail,
        ContentHash = m.ContentHash,
        FileName = m.FileName,
        MimeType = m.MimeType,
        FileSize = m.FileSize,
        CreationDateUtc = m.CreationDateUtc,
        UploadedDateUtc = m.UploadedDateUtc,
        RelativeStoragePath = m.RelativeStoragePath,
        ThumbnailPath = m.ThumbnailPath,
        Width = m.Width,
        Height = m.Height,
        DurationMs = m.DurationMs,
        DeviceId = m.DeviceId,
        DeviceName = m.Device != null ? m.Device.DeviceName : null,
        OriginalFolderPath = m.OriginalFolderPath
    };
}
