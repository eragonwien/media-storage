namespace PictureStorageSync.MobileApp.Data.Enums;

public enum UploadState : byte
{
    None = 0,

    New = 1,

    InProgress = 2,

    Completed = 3,

    Failed = 4,

    Retry = 5,
}
