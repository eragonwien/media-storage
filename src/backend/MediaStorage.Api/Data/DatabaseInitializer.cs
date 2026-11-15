using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using MediaStorage.Api.Configuration;

namespace MediaStorage.Api.Data;

public class DatabaseInitializer : IDatabaseInitializer
{
    private readonly StorageOptions _options;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(IOptions<StorageOptions> options, ILogger<DatabaseInitializer> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var dbPath = Path.GetFullPath(_options.DatabasePath);
        var dbDir = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrEmpty(dbDir) && !Directory.Exists(dbDir))
        {
            Directory.CreateDirectory(dbDir);
        }

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared
        }.ToString();

        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        // Configure SQLite PRAGMAs for performance on low-spec server
        await using (var pragmaCmd = connection.CreateCommand())
        {
            pragmaCmd.CommandText = @"
                PRAGMA journal_mode = WAL;
                PRAGMA synchronous = NORMAL;
                PRAGMA foreign_keys = ON;
                PRAGMA temp_store = MEMORY;
            ";
            await pragmaCmd.ExecuteNonQueryAsync(cancellationToken);
        }

        const string schemaSql = @"
            CREATE TABLE IF NOT EXISTS Users (
                UserId TEXT PRIMARY KEY,
                Email TEXT NOT NULL UNIQUE,
                DisplayName TEXT,
                PictureUrl TEXT,
                CreatedAtUtc INTEGER NOT NULL,
                LastLoginUtc INTEGER NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Devices (
                DeviceId TEXT PRIMARY KEY,
                UserId TEXT NOT NULL,
                DeviceName TEXT NOT NULL,
                LastSeenUtc INTEGER NOT NULL,
                FOREIGN KEY(UserId) REFERENCES Users(UserId)
            );

            CREATE TABLE IF NOT EXISTS MediaFiles (
                Id TEXT PRIMARY KEY,
                UserId TEXT NOT NULL,
                UserEmail TEXT NOT NULL,
                ContentHash TEXT NOT NULL,
                FileName TEXT NOT NULL,
                MimeType TEXT NOT NULL,
                FileSize INTEGER NOT NULL,
                CreationDateUtc INTEGER NOT NULL,
                UploadedDateUtc INTEGER NOT NULL,
                RelativeStoragePath TEXT NOT NULL,
                ThumbnailPath TEXT,
                Width INTEGER,
                Height INTEGER,
                DurationMs INTEGER,
                DeviceId TEXT NOT NULL,
                OriginalFolderPath TEXT,
                FOREIGN KEY(UserId) REFERENCES Users(UserId),
                FOREIGN KEY(DeviceId) REFERENCES Devices(DeviceId),
                CONSTRAINT UQ_User_ContentHash UNIQUE (UserId, ContentHash)
            );

            CREATE INDEX IF NOT EXISTS IX_MediaFiles_User_Hash ON MediaFiles(UserId, ContentHash);
            CREATE INDEX IF NOT EXISTS IX_MediaFiles_User_CreationDate ON MediaFiles(UserId, CreationDateUtc DESC);
            CREATE INDEX IF NOT EXISTS IX_MediaFiles_UserEmail ON MediaFiles(UserEmail);
            CREATE INDEX IF NOT EXISTS IX_Devices_UserId ON Devices(UserId);
        ";

        await using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = schemaSql;
            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        _logger.LogInformation("Database initialized successfully at {DbPath}", dbPath);
    }
}
