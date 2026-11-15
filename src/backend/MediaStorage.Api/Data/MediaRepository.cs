using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using MediaStorage.Api.Configuration;
using MediaStorage.Api.Data.Models;

namespace MediaStorage.Api.Data;

public class MediaRepository : IMediaRepository
{
    private readonly string _connectionString;

    public MediaRepository(IOptions<StorageOptions> options)
    {
        var dbPath = Path.GetFullPath(options.Value.DatabasePath);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared
        }.ToString();
    }

    private async Task<SqliteConnection> OpenConnectionAsync(CancellationToken ct)
    {
        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(ct);
        return connection;
    }

    public async Task UpsertUserAsync(UserEntity user, CancellationToken ct = default)
    {
        await using var conn = await OpenConnectionAsync(ct);
        const string sql = @"
            INSERT INTO Users (UserId, Email, DisplayName, PictureUrl, CreatedAtUtc, LastLoginUtc)
            VALUES (@UserId, @Email, @DisplayName, @PictureUrl, @CreatedAtUtc, @LastLoginUtc)
            ON CONFLICT(UserId) DO UPDATE SET
                Email = excluded.Email,
                DisplayName = coalesce(excluded.DisplayName, Users.DisplayName),
                PictureUrl = coalesce(excluded.PictureUrl, Users.PictureUrl),
                LastLoginUtc = excluded.LastLoginUtc;
        ";
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@UserId", user.UserId);
        cmd.Parameters.AddWithValue("@Email", user.Email.ToLowerInvariant());
        cmd.Parameters.AddWithValue("@DisplayName", (object?)user.DisplayName ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@PictureUrl", (object?)user.PictureUrl ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CreatedAtUtc", user.CreatedAtUtc);
        cmd.Parameters.AddWithValue("@LastLoginUtc", user.LastLoginUtc);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<UserEntity?> GetUserByIdAsync(string userId, CancellationToken ct = default)
    {
        await using var conn = await OpenConnectionAsync(ct);
        const string sql = "SELECT UserId, Email, DisplayName, PictureUrl, CreatedAtUtc, LastLoginUtc FROM Users WHERE UserId = @UserId LIMIT 1;";
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@UserId", userId);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (await reader.ReadAsync(ct))
        {
            return new UserEntity
            {
                UserId = reader.GetString(0),
                Email = reader.GetString(1),
                DisplayName = reader.IsDBNull(2) ? null : reader.GetString(2),
                PictureUrl = reader.IsDBNull(3) ? null : reader.GetString(3),
                CreatedAtUtc = reader.GetInt64(4),
                LastLoginUtc = reader.GetInt64(5)
            };
        }
        return null;
    }

    public async Task<UserEntity?> GetUserByEmailAsync(string email, CancellationToken ct = default)
    {
        await using var conn = await OpenConnectionAsync(ct);
        const string sql = "SELECT UserId, Email, DisplayName, PictureUrl, CreatedAtUtc, LastLoginUtc FROM Users WHERE lower(Email) = @Email LIMIT 1;";
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@Email", email.ToLowerInvariant());

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (await reader.ReadAsync(ct))
        {
            return new UserEntity
            {
                UserId = reader.GetString(0),
                Email = reader.GetString(1),
                DisplayName = reader.IsDBNull(2) ? null : reader.GetString(2),
                PictureUrl = reader.IsDBNull(3) ? null : reader.GetString(3),
                CreatedAtUtc = reader.GetInt64(4),
                LastLoginUtc = reader.GetInt64(5)
            };
        }
        return null;
    }

    public async Task UpsertDeviceAsync(DeviceEntity device, CancellationToken ct = default)
    {
        await using var conn = await OpenConnectionAsync(ct);
        const string sql = @"
            INSERT INTO Devices (DeviceId, UserId, DeviceName, LastSeenUtc)
            VALUES (@DeviceId, @UserId, @DeviceName, @LastSeenUtc)
            ON CONFLICT(DeviceId) DO UPDATE SET
                UserId = excluded.UserId,
                DeviceName = excluded.DeviceName,
                LastSeenUtc = excluded.LastSeenUtc;
        ";
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@DeviceId", device.DeviceId);
        cmd.Parameters.AddWithValue("@UserId", device.UserId);
        cmd.Parameters.AddWithValue("@DeviceName", device.DeviceName);
        cmd.Parameters.AddWithValue("@LastSeenUtc", device.LastSeenUtc);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<Dictionary<string, string>> GetExistingHashesForUserAsync(string userId, IEnumerable<string> hashes, CancellationToken ct = default)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var hashList = hashes.Distinct().ToList();
        if (hashList.Count == 0) return result;

        await using var conn = await OpenConnectionAsync(ct);

        // Process in batches of 500 to prevent SQLite variable limits
        const int batchSize = 500;
        for (int i = 0; i < hashList.Count; i += batchSize)
        {
            var batch = hashList.Skip(i).Take(batchSize).ToList();
            await using var cmd = conn.CreateCommand();

            var paramNames = new List<string>();
            cmd.Parameters.AddWithValue("@UserId", userId);
            for (int j = 0; j < batch.Count; j++)
            {
                var paramName = $"@h{j}";
                paramNames.Add(paramName);
                cmd.Parameters.AddWithValue(paramName, batch[j]);
            }

            cmd.CommandText = $"SELECT ContentHash, Id FROM MediaFiles WHERE UserId = @UserId AND ContentHash IN ({string.Join(",", paramNames)});";

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                result[reader.GetString(0)] = reader.GetString(1);
            }
        }

        return result;
    }

    public async Task InsertMediaAsync(MediaEntity media, CancellationToken ct = default)
    {
        await using var conn = await OpenConnectionAsync(ct);

        // Ensure user exists to satisfy foreign key constraint
        const string ensureUserSql = @"
            INSERT INTO Users (UserId, Email, DisplayName, PictureUrl, CreatedAtUtc, LastLoginUtc)
            VALUES (@UserId, @Email, @Email, NULL, @CreatedAtUtc, @LastLoginUtc)
            ON CONFLICT(UserId) DO NOTHING;
        ";
        await using (var userCmd = conn.CreateCommand())
        {
            userCmd.CommandText = ensureUserSql;
            userCmd.Parameters.AddWithValue("@UserId", media.UserId);
            userCmd.Parameters.AddWithValue("@Email", media.UserEmail.ToLowerInvariant());
            userCmd.Parameters.AddWithValue("@CreatedAtUtc", media.UploadedDateUtc);
            userCmd.Parameters.AddWithValue("@LastLoginUtc", media.UploadedDateUtc);
            await userCmd.ExecuteNonQueryAsync(ct);
        }

        // Ensure device exists to satisfy foreign key constraint
        if (!string.IsNullOrWhiteSpace(media.DeviceId))
        {
            const string ensureDeviceSql = @"
                INSERT INTO Devices (DeviceId, UserId, DeviceName, LastSeenUtc)
                VALUES (@DeviceId, @UserId, @DeviceId, @LastSeenUtc)
                ON CONFLICT(DeviceId) DO NOTHING;
            ";
            await using (var devCmd = conn.CreateCommand())
            {
                devCmd.CommandText = ensureDeviceSql;
                devCmd.Parameters.AddWithValue("@DeviceId", media.DeviceId);
                devCmd.Parameters.AddWithValue("@UserId", media.UserId);
                devCmd.Parameters.AddWithValue("@LastSeenUtc", media.UploadedDateUtc);
                await devCmd.ExecuteNonQueryAsync(ct);
            }
        }

        const string sql = @"
            INSERT INTO MediaFiles (
                Id, UserId, UserEmail, ContentHash, FileName, MimeType, FileSize,
                CreationDateUtc, UploadedDateUtc, RelativeStoragePath, ThumbnailPath,
                Width, Height, DurationMs, DeviceId, OriginalFolderPath
            ) VALUES (
                @Id, @UserId, @UserEmail, @ContentHash, @FileName, @MimeType, @FileSize,
                @CreationDateUtc, @UploadedDateUtc, @RelativeStoragePath, @ThumbnailPath,
                @Width, @Height, @DurationMs, @DeviceId, @OriginalFolderPath
            )
            ON CONFLICT(UserId, ContentHash) DO UPDATE SET
                UploadedDateUtc = excluded.UploadedDateUtc,
                RelativeStoragePath = excluded.RelativeStoragePath;
        ";

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@Id", media.Id);
        cmd.Parameters.AddWithValue("@UserId", media.UserId);
        cmd.Parameters.AddWithValue("@UserEmail", media.UserEmail.ToLowerInvariant());
        cmd.Parameters.AddWithValue("@ContentHash", media.ContentHash);
        cmd.Parameters.AddWithValue("@FileName", media.FileName);
        cmd.Parameters.AddWithValue("@MimeType", media.MimeType);
        cmd.Parameters.AddWithValue("@FileSize", media.FileSize);
        cmd.Parameters.AddWithValue("@CreationDateUtc", media.CreationDateUtc);
        cmd.Parameters.AddWithValue("@UploadedDateUtc", media.UploadedDateUtc);
        cmd.Parameters.AddWithValue("@RelativeStoragePath", media.RelativeStoragePath);
        cmd.Parameters.AddWithValue("@ThumbnailPath", (object?)media.ThumbnailPath ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Width", (object?)media.Width ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Height", (object?)media.Height ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@DurationMs", (object?)media.DurationMs ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@DeviceId", media.DeviceId);
        cmd.Parameters.AddWithValue("@OriginalFolderPath", (object?)media.OriginalFolderPath ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<MediaEntity?> GetMediaByIdAsync(string mediaId, string userId, CancellationToken ct = default)
    {
        await using var conn = await OpenConnectionAsync(ct);
        const string sql = @"
            SELECT Id, UserId, UserEmail, ContentHash, FileName, MimeType, FileSize,
                   CreationDateUtc, UploadedDateUtc, RelativeStoragePath, ThumbnailPath,
                   Width, Height, DurationMs, DeviceId, OriginalFolderPath
            FROM MediaFiles
            WHERE Id = @Id AND UserId = @UserId
            LIMIT 1;
        ";
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@Id", mediaId);
        cmd.Parameters.AddWithValue("@UserId", userId);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (await reader.ReadAsync(ct))
        {
            return MapReaderToMediaEntity(reader);
        }
        return null;
    }

    public async Task<List<MediaEntity>> GetMediaFeedAsync(string userId, int pageSize, long? beforeTimestampUtc, string? filterMimePrefix, CancellationToken ct = default)
    {
        await using var conn = await OpenConnectionAsync(ct);
        var sql = @"
            SELECT Id, UserId, UserEmail, ContentHash, FileName, MimeType, FileSize,
                   CreationDateUtc, UploadedDateUtc, RelativeStoragePath, ThumbnailPath,
                   Width, Height, DurationMs, DeviceId, OriginalFolderPath
            FROM MediaFiles
            WHERE UserId = @UserId
        ";

        if (beforeTimestampUtc.HasValue)
        {
            sql += " AND CreationDateUtc < @BeforeTimestampUtc ";
        }

        if (!string.IsNullOrWhiteSpace(filterMimePrefix))
        {
            sql += " AND MimeType LIKE @FilterMimePrefix ";
        }

        sql += " ORDER BY CreationDateUtc DESC LIMIT @PageSize;";

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@UserId", userId);
        cmd.Parameters.AddWithValue("@PageSize", Math.Clamp(pageSize, 1, 500));

        if (beforeTimestampUtc.HasValue)
        {
            cmd.Parameters.AddWithValue("@BeforeTimestampUtc", beforeTimestampUtc.Value);
        }

        if (!string.IsNullOrWhiteSpace(filterMimePrefix))
        {
            cmd.Parameters.AddWithValue("@FilterMimePrefix", filterMimePrefix.Trim() + "%");
        }

        var list = new List<MediaEntity>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(MapReaderToMediaEntity(reader));
        }
        return list;
    }

    public async Task UpdateThumbnailPathAsync(string mediaId, string thumbnailPath, int? width, int? height, CancellationToken ct = default)
    {
        await using var conn = await OpenConnectionAsync(ct);
        const string sql = @"
            UPDATE MediaFiles
            SET ThumbnailPath = @ThumbnailPath,
                Width = coalesce(@Width, Width),
                Height = coalesce(@Height, Height)
            WHERE Id = @Id;
        ";
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@Id", mediaId);
        cmd.Parameters.AddWithValue("@ThumbnailPath", thumbnailPath);
        cmd.Parameters.AddWithValue("@Width", (object?)width ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Height", (object?)height ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<(long totalFiles, long totalBytes)> GetUserStorageStatsAsync(string userId, CancellationToken ct = default)
    {
        await using var conn = await OpenConnectionAsync(ct);
        const string sql = @"
            SELECT count(*), coalesce(sum(FileSize), 0)
            FROM MediaFiles
            WHERE UserId = @UserId;
        ";
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@UserId", userId);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (await reader.ReadAsync(ct))
        {
            return (reader.GetInt64(0), reader.GetInt64(1));
        }
        return (0, 0);
    }

    public async Task<bool> MediaExistsByHashAsync(string userId, string contentHash, CancellationToken ct = default)
    {
        await using var conn = await OpenConnectionAsync(ct);
        const string sql = "SELECT 1 FROM MediaFiles WHERE UserId = @UserId AND ContentHash = @ContentHash LIMIT 1;";
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@UserId", userId);
        cmd.Parameters.AddWithValue("@ContentHash", contentHash);

        var result = await cmd.ExecuteScalarAsync(ct);
        return result != null;
    }

    private static MediaEntity MapReaderToMediaEntity(SqliteDataReader reader)
    {
        return new MediaEntity
        {
            Id = reader.GetString(0),
            UserId = reader.GetString(1),
            UserEmail = reader.GetString(2),
            ContentHash = reader.GetString(3),
            FileName = reader.GetString(4),
            MimeType = reader.GetString(5),
            FileSize = reader.GetInt64(6),
            CreationDateUtc = reader.GetInt64(7),
            UploadedDateUtc = reader.GetInt64(8),
            RelativeStoragePath = reader.GetString(9),
            ThumbnailPath = reader.IsDBNull(10) ? null : reader.GetString(10),
            Width = reader.IsDBNull(11) ? null : reader.GetInt32(11),
            Height = reader.IsDBNull(12) ? null : reader.GetInt32(12),
            DurationMs = reader.IsDBNull(13) ? null : reader.GetInt64(13),
            DeviceId = reader.GetString(14),
            OriginalFolderPath = reader.IsDBNull(15) ? null : reader.GetString(15)
        };
    }
}
