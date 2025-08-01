namespace MediaStorage.Shared.Common.Enums;

public enum UploadState : byte
{
    None = 0,
    Initialized = 1,
    ContentReady = 2,
    Completed = 3,
    Duplication = 4,
}
