namespace MediaStorage.Api.Common.Configuration;

public class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>
    /// Base directory for stored media files and thumbnails.
    /// If empty or not configured, defaults to a "media" folder within the OS LocalApplicationData directory.
    /// </summary>
    public string? BasePath { get; set; }

    /// <summary>
    /// File path for the SQLite database.
    /// If empty or not configured, defaults to "mediastorage.db" within the OS LocalApplicationData directory.
    /// </summary>
    public string? DatabasePath { get; set; }

    /// <summary>
    /// Resolves the default application data directory for the current operating system:
    /// - Windows: %LOCALAPPDATA%\MediaStorage (e.g. C:\Users\&lt;User&gt;\AppData\Local\MediaStorage)
    /// - Linux: $XDG_DATA_HOME/MediaStorage or ~/.local/share/MediaStorage
    /// </summary>
    public static string GetDefaultAppDataFolder()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localAppData))
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            localAppData = !string.IsNullOrWhiteSpace(home)
                ? Path.Combine(home, ".local", "share")
                : AppContext.BaseDirectory;
        }

        return Path.Combine(localAppData, "MediaStorage");
    }

    /// <summary>
    /// Returns the absolute path to the database file.
    /// </summary>
    public string GetResolvedDatabasePath()
    {
        if (!string.IsNullOrWhiteSpace(DatabasePath))
        {
            return Path.GetFullPath(DatabasePath);
        }

        return Path.Combine(GetDefaultAppDataFolder(), "mediastorage.db");
    }

    /// <summary>
    /// Returns the absolute base directory for media storage.
    /// </summary>
    public string GetResolvedBasePath()
    {
        if (!string.IsNullOrWhiteSpace(BasePath))
        {
            return Path.GetFullPath(BasePath);
        }

        return Path.Combine(GetDefaultAppDataFolder(), "media");
    }
}
