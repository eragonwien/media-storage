# 01 - Media Storage & Background Sync: Master Architecture & Implementation Plan

> **Project Goal**: Build a lightweight, resilient, self-hosted media storage system consisting of a **Kotlin/Jetpack Compose Android app**, a **.NET 10 Minimal API + gRPC backend**, and a **.NET Blazor management web app**. The system enables Android users to log in securely with **Google Authentication**, pick folders to execute background delta syncs with real-time percentage notifications, deduplicate media on-device prior to upload, organize backend storage systematically **grouped by user at the root** and partitioned by date/hash (ensuring full data recoverability if the database is lost), and browse media ordered chronologically by original creation date with seamless cross-device continuity.

---

## 1. System Overview & Architecture

```mermaid
flowchart TD
    subgraph GoogleAuth["Google Identity Platform"]
        GAuth["Google OAuth2 / OpenID Connect\n(ID Token Provider)"]
    end

    subgraph Android["Android Client (Kotlin + Jetpack)"]
        LoginScreen["Login UI\n(Android Credential Manager)"]
        UI["Compose UI\n(Gallery, Folder Picker, Settings)"]
        BearerAuth["Bearer Auth Provider\n(gRPC CallCredentials)"]
        SyncMgr["Sync Engine\n(WorkManager Foreground Service)"]
        Hasher["On-Device Hasher\n(xxHash64 / BLAKE3)"]
        LocalDB[("Local Room DB\n(User Cache, Hash Cache, Sync State)")]
        NsdClient["NSD / mDNS Resolver\n& Host Config"]
        
        LoginScreen --> LocalDB
        UI --> SyncMgr
        SyncMgr --> Hasher
        SyncMgr --> LocalDB
        SyncMgr --> BearerAuth
        SyncMgr --> NsdClient
    end

    subgraph BackendHost["Home Server / Low-Spec Device (Linux/Raspberry Pi)"]
        AuthFilter["JWT / Google Token Validator\n(Extracts Email & Sub)"]
        gRPC["gRPC Service\n(HTTP/2, Streaming Uploads)"]
        MinimalApi["Minimal API\n(Health, Thumbnails, Web API)"]
        BlazorWeb["Blazor Management Web App\n(Stats, Logs, User Libraries)"]
        SQLite[("SQLite DB\n(Users, Media Metadata, Hashes)")]
        DiskStorage[("Structured Per-User Storage\n/users/{email}/media/YYYY/MM/...")]

        AuthFilter --> gRPC
        AuthFilter --> MinimalApi
        gRPC --> SQLite
        gRPC --> DiskStorage
        MinimalApi --> SQLite
        MinimalApi --> DiskStorage
        BlazorWeb --> SQLite
    end

    LoginScreen -- "1. Authenticate" --> GAuth
    GAuth -- "2. ID Token (JWT)" --> LoginScreen
    BearerAuth -- "Authorization: Bearer <ID_TOKEN>" --> AuthFilter
    AuthFilter -- "3. Validate Token Signature" --> GAuth
    UI -- "gRPC / HTTP (Thumbnails & Gallery)" --> AuthFilter
    UI -- "mDNS / Ping" --> MinimalApi
```

### Key Technical Characteristics
1. **Google Authentication & Multi-Device Continuity**:
   * Users sign in using **Google Authentication** (Android Credential Manager on mobile; Google OAuth on Blazor Web).
   * User identity is rooted in their unique verified Google email address (`email` claim) and subject ID (`sub`).
   * **Phone Replacement Guarantee**: If a user switches phones, signing into the Google account restores instant access to their entire historical media library directly from the backend.
2. **Disaster-Proof, User-Grouped Storage Architecture**:
   * Media files are stored grouped by user at the root folder: `/var/data/mediastorage/users/{user_email}/media/{YYYY}/{MM}/{hash_prefix_2}/{file_hash}.{ext}`.
   * **Zero DB Dependency for Disaster Recovery**: If the SQLite database is corrupted or lost, a simple re-indexing script can walk the directory structure and fully reconstruct the user ownership and media timeline purely from the folder paths and embedded EXIF/metadata.
   * **No Flat Folders**: Beneath each user root, files are partitioned by Year, Month, and Hash Prefix to prevent Linux filesystem inode and `readdir` performance degradation on 50,000+ files.
3. **Low Backend Overhead with On-Device Hashing**:
   * Deduplication hashing is executed entirely on-device using ultra-fast **xxHash64** or **BLAKE3** (~5–10 GB/s on mobile CPU).
   * Android queries the backend with candidate hash fingerprints; the backend inspects an indexed SQLite hash table scoped to that user and instructs the mobile app to upload *only* novel media.
4. **Resilient Background Execution**:
   * Android `WorkManager` with a `ForegroundService` provides foreground notification updates showing overall sync progress in percentages (`[###-------] 34% (120/350 files)`), supports pausing/canceling, and survives app backgrounding.
5. **Dynamic Host Resolution**:
   * Automatic LAN discovery using Network Service Discovery (mDNS/Zeroconf), alongside a manual IP/Port configuration panel with an instant "Test Connection" ping tool.
6. **Chronological Media Gallery**:
   * The gallery arranges photos and videos using their authentic capture date (`EXIF DateTimeOriginal` / MediaStore `DATE_TAKEN`), never using the server upload timestamp.

---

## 2. Solution Structure & Repository Layout

```text
media-storage/
├── .github/
│   └── workflows/
│       └── release-backend.yml       # Velopack packaging & GitHub Releases CI/CD
├── plans/
│   └── 01-media-sync-and-storage-master-plan.md
├── scripts/
│   ├── setup-systemd-service.sh      # Linux systemd unit configuration (Velopack-compatible)
│   └── rebuild-db-from-storage.sh    # Disaster recovery: reconstruct DB from disk
├── src/
│   ├── backend/
│   │   ├── MediaStorage.sln
│   │   ├── MediaStorage.Shared/      # Protobuf contracts, DTOs, common models
│   │   │   ├── Protos/
│   │   │   │   ├── sync.proto        # Delta sync & upload streaming
│   │   │   │   ├── media.proto       # Gallery, metadata, thumbnails
│   │   │   │   └── discovery.proto   # Health check & host ping
│   │   │   └── MediaStorage.Shared.csproj
│   │   ├── MediaStorage.Api/         # Minimal API + gRPC Core Service
│   │   │   ├── Common/               # Auth, Storage, Database, Imaging
│   │   │   ├── Features/             # Discovery, Media, Sync, Updates
│   │   │   │   └── Updates/          # Velopack GitHub update manager & endpoints
│   │   │   ├── Program.cs            # VelopackApp.Build().Run() & service host
│   │   │   └── appsettings.json
│   │   └── MediaStorage.Api/         # Unified .NET 10 gRPC + Blazor Management Service
│   │       ├── Auth/                 # Google OAuth configuration for Web
│   │       ├── Components/           # Blazor Pages (Dashboard, User Gallery, Devices)
│   │       ├── Services/             # Backend service clients
│   │       └── Program.cs
│   └── mobileapp/                    # Android Project (Kotlin + Compose)
│       ├── app/
│       │   ├── src/main/
│       │   │   ├── proto/            # Symlinked or copied .proto definitions
│       │   │   ├── java/dev/eragonwien/mediastorage/
│       │   │   │   ├── auth/         # Google Credential Manager & Token Manager
│       │   │   │   ├── data/         # Room DB, DataStore, gRPC Client Repositories
│       │   │   │   ├── domain/       # UseCases, Hashing, Discovery Models
│       │   │   │   ├── worker/       # WorkManager Foreground SyncWorker
│       │   │   │   ├── discovery/    # NsdManager mDNS & Ping Service
│       │   │   │   ├── ui/           # Compose Screens (Auth, Gallery, Sync, Settings)
│       │   │   │   └── MainActivity.kt
│       │   │   └── AndroidManifest.xml
│       │   └── build.gradle.kts
│       └── gradle/
```

---

## 3. Communication Contracts & Security Protocols

### 3.1 Google Authentication Flow
```mermaid
sequenceDiagram
    autonumber
    actor User
    participant Android as Android App
    participant Google as Google Identity
    participant Backend as .NET gRPC Backend

    User->>Android: Click "Sign in with Google"
    Android->>Google: Credential Manager GetCredentialRequest(GoogleIdOption)
    Google-->>Android: GoogleIdTokenCredential (ID Token JWT)
    Android->>Android: Store ID Token & Refresh Strategy in Secure DataStore
    Android->>Backend: gRPC RPC with Header "Authorization: Bearer <ID_TOKEN>"
    Backend->>Backend: Validate Token against Google Public Keys (JWKS)
    Backend->>Backend: Extract Claims (email, sub, name) & upsert User in SQLite
    Backend-->>Android: Authenticated Response (Sync / Media Feed / Ping)
```

### 3.2 Protobuf Specifications

#### `discovery.proto`
```protobuf
syntax = "proto3";

package mediastorage;
option csharp_namespace = "MediaStorage.Shared.Protos";
option java_package = "dev.eragonwien.mediastorage.proto";
option java_multiple_files = true;

service DiscoveryService {
  // Public ping (unauthenticated) for network discovery & connectivity check
  rpc Ping (PingRequest) returns (PingResponse);

  // Authenticated call returning user-specific server information
  rpc GetServerInfo (ServerInfoRequest) returns (ServerInfoResponse);
}

message PingRequest {
  string client_id = 1;
  int64 client_timestamp_utc = 2;
}

message PingResponse {
  string server_name = 1;
  string server_version = 2;
  int64 server_timestamp_utc = 3;
  bool is_ready = 4;
}

message ServerInfoRequest {}

message ServerInfoResponse {
  string server_id = 1;
  string authenticated_user_email = 2;
  int64 storage_total_bytes = 3;
  int64 storage_free_bytes = 4;
  int64 user_media_count = 5;
  int64 user_media_total_bytes = 6;
}
```

#### `sync.proto`
```protobuf
syntax = "proto3";

package mediastorage;
option csharp_namespace = "MediaStorage.Shared.Protos";
option java_package = "dev.eragonwien.mediastorage.proto";
option java_multiple_files = true;

// All SyncService methods require valid Google Bearer Token in Call Context
service SyncService {
  // 1. Client sends candidate hash list; Server checks existing hashes for THIS user
  rpc CheckCandidates (CheckCandidatesRequest) returns (CheckCandidatesResponse);

  // 2. Client streams file chunks for novel items
  rpc UploadMedia (stream UploadMediaChunk) returns (UploadMediaSummary);
}

message CandidateItem {
  string client_item_id = 1;      // Local Android MediaStore URI or ID
  string content_hash = 2;         // Fast hash (xxHash64 or BLAKE3 hex)
  int64 file_size = 3;             // Bytes
  int64 creation_date_utc = 4;     // Unix milliseconds from EXIF / DATE_TAKEN
  string file_name = 5;
  string mime_type = 6;
  string relative_path = 7;        // Relative folder path on client
}

message CheckCandidatesRequest {
  string device_id = 1;
  repeated CandidateItem candidates = 2;
}

message CandidateCheckResult {
  string client_item_id = 1;
  string content_hash = 2;
  bool already_exists = 3;         // If true, client skips uploading
  string existing_media_id = 4;    // Server media ID if duplicate
}

message CheckCandidatesResponse {
  repeated CandidateCheckResult results = 1;
}

message UploadMediaChunk {
  oneof data {
    UploadMediaMetadata metadata = 1; // Sent once at start of stream
    bytes chunk = 2;                  // File byte payload (e.g. 64KB blocks)
  }
}

message UploadMediaMetadata {
  string client_item_id = 1;
  string device_id = 2;
  string content_hash = 3;
  string file_name = 4;
  string mime_type = 5;
  int64 file_size = 6;
  int64 creation_date_utc = 7;
  string original_folder = 8;
  int32 width = 9;
  int32 height = 10;
  int64 duration_ms = 11;          // For video
}

message UploadMediaSummary {
  bool success = 1;
  string media_id = 2;
  string error_message = 3;
  int64 bytes_written = 4;
}
```

#### `media.proto`
```protobuf
syntax = "proto3";

package mediastorage;
option csharp_namespace = "MediaStorage.Shared.Protos";
option java_package = "dev.eragonwien.mediastorage.proto";
option java_multiple_files = true;

// All MediaService methods require valid Google Bearer Token; returns ONLY caller's media
service MediaService {
  rpc GetMediaFeed (MediaFeedRequest) returns (MediaFeedResponse);
  rpc GetThumbnail (ThumbnailRequest) returns (stream ThumbnailChunk);
  rpc GetMediaDetails (MediaDetailsRequest) returns (MediaDetailsResponse);
}

message MediaFeedRequest {
  int32 page_size = 1;
  string cursor = 2;               // Creation timestamp or pagination token
  string filter_mime_prefix = 3;   // "image/" or "video/" or empty
}

message MediaItemDto {
  string id = 1;
  string content_hash = 2;
  string file_name = 3;
  string mime_type = 4;
  int64 file_size = 5;
  int64 creation_date_utc = 6;
  int32 width = 7;
  int32 height = 8;
  int64 duration_ms = 9;
  string thumbnail_url = 10;
}

message MediaFeedResponse {
  repeated MediaItemDto items = 1;
  string next_cursor = 2;
  bool has_more = 3;
}

message ThumbnailRequest {
  string media_id = 1;
  int32 target_size = 2;           // e.g. 256 for grid, 512 for preview
}

message ThumbnailChunk {
  bytes data = 1;
}

message MediaDetailsRequest {
  string media_id = 1;
}

message MediaDetailsResponse {
  MediaItemDto media = 1;
  string original_path = 2;
  int64 upload_date_utc = 3;
  string device_name = 4;
}
```

---

## 4. User-Grouped Backend Storage & Disaster Recovery Architecture

### 4.1 Storage Layout (Grouped by User at Root)
To guarantee that user media is identifiable even if the database is wiped, the root folder explicitly partitions by the user's verified email:

```text
/var/data/mediastorage/
├── users/
│   ├── alice.doe@gmail.com/
│   │   ├── media/
│   │   │   └── 2026/
│   │   │       ├── 11/
│   │   │       │   ├── a1/
│   │   │       │   │   └── a1f8b3c99021e84d.jpg
│   │   │       │   └── 5e/
│   │   │       │       └── 5e092dca38914ba2.mp4
│   │   │       └── 12/
│   │   └── thumbs/
│   │       └── 256/
│   │           └── a1/
│   │               └── a1f8b3c99021e84d.webp
│   └── bob.smith@gmail.com/
│       ├── media/
│       │   └── 2025/
│       │       └── 08/
│       │           └── c4/
│       │               └── c4930d81e9f1a23b.jpg
│       └── thumbs/
│           └── 256/
│               └── c4/
│                   └── c4930d81e9f1a23b.webp
└── db/
    └── mediastorage.db   (SQLite database file)
```

**Key Architectural Rules:**
1. **User Segregation**: Each user's media lives in a dedicated folder named by their sanitized email (`alice.doe@gmail.com`).
2. **Deterministic Sub-Partitioning**: Inside the user directory, files are organized as `media/{YYYY}/{MM}/{hash_prefix_2}/{file_hash}.{ext}`.
3. **Disaster Recovery (DB Loss Scenario)**:
   * If `mediastorage.db` is destroyed, the server administrator can run `scripts/rebuild-db-from-storage.sh`.
   * The script scans `/var/data/mediastorage/users/*`, reads the email from the directory name, reads the original capture date from EXIF tags or the folder year/month, calculates the hash, and regenerates the SQLite database with 100% integrity.

---

## 5. SQLite Database Schema & Multi-Tenancy

```sql
-- Users table populated automatically on first Google sign-in
CREATE TABLE Users (
    UserId TEXT PRIMARY KEY,                   -- Google 'sub' claim
    Email TEXT NOT NULL UNIQUE,                -- Google 'email' claim (lowercase)
    DisplayName TEXT,
    PictureUrl TEXT,
    CreatedAtUtc INTEGER NOT NULL,
    LastLoginUtc INTEGER NOT NULL
);

CREATE TABLE Devices (
    DeviceId TEXT PRIMARY KEY,
    UserId TEXT NOT NULL,
    DeviceName TEXT NOT NULL,
    LastSeenUtc INTEGER NOT NULL,
    FOREIGN KEY(UserId) REFERENCES Users(UserId)
);

CREATE TABLE MediaFiles (
    Id TEXT PRIMARY KEY,                       -- UUID
    UserId TEXT NOT NULL,                      -- Google 'sub' claim
    UserEmail TEXT NOT NULL,                   -- Redundant for fast query and disaster recovery matching
    ContentHash TEXT NOT NULL,                 -- xxHash64 / BLAKE3
    FileName TEXT NOT NULL,                    -- "IMG_20261115_120000.jpg"
    MimeType TEXT NOT NULL,                    -- "image/jpeg", "video/mp4"
    FileSize INTEGER NOT NULL,                 -- Bytes
    CreationDateUtc INTEGER NOT NULL,          -- EXIF Date Taken / Video Created (Indexed)
    UploadedDateUtc INTEGER NOT NULL,          -- Server receipt time
    RelativeStoragePath TEXT NOT NULL,         -- "users/alice@gmail.com/media/2026/11/a1/a1f8b3c99021e84d.jpg"
    ThumbnailPath TEXT,                        -- "users/alice@gmail.com/thumbs/256/a1/a1f8b3c99021e84d.webp"
    Width INTEGER,
    Height INTEGER,
    DurationMs INTEGER,                        -- 0 for images, ms for video
    DeviceId TEXT NOT NULL,
    OriginalFolderPath TEXT,                   -- "DCIM/Camera"
    FOREIGN KEY(UserId) REFERENCES Users(UserId),
    FOREIGN KEY(DeviceId) REFERENCES Devices(DeviceId),
    CONSTRAINT UQ_User_ContentHash UNIQUE (UserId, ContentHash) -- Scoped deduplication per user
);

CREATE INDEX IX_MediaFiles_User_Hash ON MediaFiles(UserId, ContentHash);
CREATE INDEX IX_MediaFiles_User_CreationDate ON MediaFiles(UserId, CreationDateUtc DESC);
CREATE INDEX IX_MediaFiles_UserEmail ON MediaFiles(UserEmail);
CREATE INDEX IX_Devices_UserId ON Devices(UserId);
```

---

## 6. Backend Authentication Implementation (.NET 10)

### 6.1 Google JWT Bearer Token Validation
In `MediaStorage.Api/Program.cs`:
```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = "https://accounts.google.com";
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuers = new[] { "https://accounts.google.com", "accounts.google.com" },
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Google:ClientId"], // Web / Android OAuth Client ID
            ValidateLifetime = true,
            NameClaimType = "name"
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddGrpc();
```

### 6.2 Authenticated User Context in gRPC Services
```csharp
[Authorize]
public class SyncServiceImpl : SyncService.SyncServiceBase
{
    private readonly IUserContext _userContext;
    private readonly IMediaRepository _db;
    private readonly IStorageManager _storage;

    public SyncServiceImpl(IUserContext userContext, IMediaRepository db, IStorageManager storage)
    {
        _userContext = userContext;
        _db = db;
        _storage = storage;
    }

    public override async Task<CheckCandidatesResponse> CheckCandidates(
        CheckCandidatesRequest request, ServerCallContext context)
    {
        // 1. Get authenticated user identity from validated claims
        var userEmail = _userContext.GetUserEmail(context.GetHttpContext().User);
        var userId = _userContext.GetUserId(context.GetHttpContext().User);

        // 2. Query only this user's existing hashes
        var hashes = request.Candidates.Select(c => c.ContentHash).Distinct().ToList();
        var existingHashSet = await _db.GetExistingHashesForUserAsync(userId, hashes);

        var response = new CheckCandidatesResponse();
        foreach (var candidate in request.Candidates)
        {
            bool exists = existingHashSet.ContainsKey(candidate.ContentHash);
            response.Results.Add(new CandidateCheckResult
            {
                ClientItemId = candidate.ClientItemId,
                ContentHash = candidate.ContentHash,
                AlreadyExists = exists,
                ExistingMediaId = exists ? existingHashSet[candidate.ContentHash] : string.Empty
            });
        }

        return response;
    }

    public override async Task<UploadMediaSummary> UploadMedia(
        IAsyncStreamReader<UploadMediaChunk> requestStream, ServerCallContext context)
    {
        var userEmail = _userContext.GetUserEmail(context.GetHttpContext().User);
        var userId = _userContext.GetUserId(context.GetHttpContext().User);

        // 1. Read metadata chunk
        if (!await requestStream.MoveNext() || requestStream.Current.DataCase != UploadMediaChunk.DataOneofCase.Metadata)
        {
            return new UploadMediaSummary { Success = false, ErrorMessage = "Missing initial metadata chunk" };
        }
        var meta = requestStream.Current.Metadata;

        // 2. Resolve target path under user's root folder:
        // /var/data/mediastorage/users/{userEmail}/media/{YYYY}/{MM}/{hash_prefix}/{hash}.{ext}
        var targetPath = _storage.ResolveUserMediaPath(userEmail, meta.CreationDateUtc, meta.ContentHash, meta.FileName);
        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);

        // 3. Direct stream-to-disk write
        long totalBytes = 0;
        await using (var fileStream = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None, 64 * 1024, true))
        {
            while (await requestStream.MoveNext())
            {
                if (requestStream.Current.DataCase == UploadMediaChunk.DataOneofCase.Chunk)
                {
                    var chunk = requestStream.Current.Chunk;
                    await fileStream.WriteAsync(chunk.Memory, context.CancellationToken);
                    totalBytes += chunk.Length;
                }
            }
        }

        // 4. Save metadata record scoped to UserId and UserEmail
        var mediaId = Guid.NewGuid().ToString("N");
        await _db.InsertMediaAsync(new MediaEntity
        {
            Id = mediaId,
            UserId = userId,
            UserEmail = userEmail,
            ContentHash = meta.ContentHash,
            FileName = meta.FileName,
            MimeType = meta.MimeType,
            FileSize = totalBytes,
            CreationDateUtc = meta.CreationDateUtc,
            RelativeStoragePath = _storage.GetRelativePath(targetPath),
            DeviceId = meta.DeviceId,
            OriginalFolderPath = meta.OriginalFolder
        });

        // 5. Enqueue background thumbnail generation
        _storage.QueueThumbnailGeneration(mediaId, userEmail, targetPath, meta.MimeType);

        return new UploadMediaSummary { Success = true, MediaId = mediaId, BytesWritten = totalBytes };
    }
}
```

---

## 7. Android Mobile Application Architecture

### 7.1 Google Sign-In with Android Credential Manager
* Dependency: `androidx.credentials:credentials` and `googleid:googleid`.
* Flow:
  1. User opens app -> if not authenticated, display `LoginScreen`.
  2. Clicking "Sign in with Google" triggers `GetCredentialRequest` with `GetGoogleIdOption`.
  3. Credential Manager returns `GoogleIdTokenCredential` with a verified Google ID Token (`idToken`) and user email.
  4. Save token and user profile in encrypted DataStore.
  5. Setup automatic token refresh when expired.
  6. Navigates user directly to `GalleryScreen` / `SyncScreen`.

### 7.2 gRPC Client Bearer Authentication (Standard CallCredentials)
Instead of a low-level client interceptor, client authentication is configured using standard gRPC `CallCredentials`. This attaches the default HTTP `Authorization: Bearer <token>` header expected and natively handled by .NET's `Microsoft.AspNetCore.Authentication.JwtBearer` middleware:
```kotlin
class BearerTokenCallCredentials(
    private val tokenProvider: suspend () -> String?
) : CallCredentials() {
    override fun applyRequestMetadata(
        requestInfo: RequestInfo,
        executor: Executor,
        applier: MetadataApplier
    ) {
        executor.execute {
            try {
                runBlocking {
                    val token = tokenProvider()
                    val headers = Metadata()
                    if (!token.isNullOrBlank()) {
                        val authHeader = Metadata.Key.of(
                            "Authorization",
                            Metadata.ASCII_STRING_MARSHALLER
                        )
                        headers.put(authHeader, "Bearer $token")
                    }
                    applier.apply(headers)
                }
            } catch (e: Throwable) {
                applier.fail(Status.UNAUTHENTICATED.withCause(e))
            }
        }
    }

    override fun thisUsesUnstableApi() {}
}
```
Stubs are attached cleanly via `stub.withCallCredentials(bearerCredentials)` without needing custom channel interceptor wrapping.

### 7.3 Multi-Device Continuity (Phone Switch Scenario)
* When a user changes phones and installs the app on Device B:
  1. User signs in with their existing Google account.
  2. Device B contacts `MediaService.GetMediaFeed(cursor = null)` with its new Google ID Token.
  3. The backend validates the token, resolves the user's `UserId`, and streams the full historical media list sorted by `CreationDateUtc DESC`.
  4. Device B immediately displays the entire photo and video gallery seamlessly without needing any manual data transfer between devices.

### 7.4 On-Device Hashing & Deduplication
* **Algorithm**: **xxHash64** / **BLAKE3**.
* Local Room DB table `LocalMediaFingerprint(uri, lastModified, size, contentHash, userEmail)`.
* When user clicks "Sync":
  1. Scan picked folder (SAF Tree URI or MediaStore).
  2. For files with matching `lastModified` and `size`, reuse cached `contentHash`.
  3. For novel files, compute `xxHash64` in 64KB buffer using Kotlin Coroutines on `Dispatchers.IO`.
  4. Send batches of 200 items to `SyncService.CheckCandidates`.
  5. The backend verifies against the user's existing records; returns only un-uploaded items.
  6. SyncWorker streams only the difference items.

### 7.5 Background Sync Worker (Foreground Service)
* `SyncWorker : CoroutineWorker` runs with `setForeground(createForegroundInfo(...))`.
* Real-time notification:
  * Progress: `setProgress(100, percent, false)` where `percent = (completedBytes / totalDeltaBytes) * 100`.
  * Text: `Uploading 12 of 48 (25%) - IMG_20261115_142010.jpg`.
  * Action: "Cancel" button.

---

## 8. Blazor Management Web App

Built as a lightweight .NET 10 Blazor app with Google Authentication:
1. **Google OAuth Integration**:
   * Users authenticate with Google.
   * Admin users can view global server stats; individual users can browse their personal storage.
2. **Dashboard View**:
   * Total storage capacity, used space, free space.
   * Per-user storage distribution: pie chart showing GB per user (`alice@gmail.com`, `bob@gmail.com`).
   * Registered devices per user and last sync timestamps.
3. **User Media Explorer**:
   * Switch between user accounts (for admin) or view own library.
   * Chronological scrolling gallery partitioned by creation date.
   * Full-resolution download and metadata inspection (EXIF data, camera model, coordinates).
4. **Disaster Recovery & Storage Integrity Tools**:
   * "Re-scan Storage" button: scans `/var/data/mediastorage/users/` to verify filesystem consistency against SQLite records.

---

## 9. Velopack Packaging, GitHub Releases & Auto-Update Engine

### 9.1 Velopack Packaging & GitHub Releases Distribution
The backend API is packaged using **[Velopack](https://velopack.io/)**, an open-source, modern installation and auto-update framework for .NET.
- **Packaging Tool**: `vpk` CLI tool (`dotnet tool install -g vpk`).
- **Release Channel**: GitHub Releases (`https://github.com/eragonwien/media-storage`).
- **Artifacts Produced**:
  - Full installers and self-contained packages per target runtime (`linux-arm64`, `linux-x64`, `win-x64`).
  - Small, efficient binary delta packages (`.nupkg`) computed automatically against prior releases.
  - `releases.linux.json` / `releases.win.json` release manifests.

#### GitHub Actions Release Pipeline (`.github/workflows/release-backend.yml`)
```yaml
name: Release Backend API (Velopack)

on:
  push:
    tags:
      - 'v*.*.*'

jobs:
  release:
    name: Build & Package Velopack Release
    runs-on: ubuntu-latest
    permissions:
      contents: write

    strategy:
      matrix:
        include:
          - rid: linux-arm64
            os: linux
          - rid: linux-x64
            os: linux
          - rid: win-x64
            os: win

    steps:
      - name: Checkout Code
        uses: actions/checkout@v4

      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '10.0.x'

      - name: Install Velopack CLI (vpk)
        run: dotnet tool install -g vpk

      - name: Publish MediaStorage.Api
        run: |
          dotnet publish src/backend/MediaStorage.Api/MediaStorage.Api.csproj \
            -c Release \
            -r ${{ matrix.rid }} \
            --self-contained true \
            -o ./publish/api/${{ matrix.rid }}

      - name: Pack with Velopack
        run: |
          vpk pack \
            -u MediaStorage.Api \
            -v ${{ github.ref_name }} \
            -p ./publish/api/${{ matrix.rid }} \
            -e MediaStorage.Api \
            -o ./releases/${{ matrix.rid }}

      - name: Upload to GitHub Releases
        env:
          GITHUB_TOKEN: ${{ secrets.GITHUB_TOKEN }}
        run: |
          vpk upload github \
            --repoUrl https://github.com/${{ github.repository }} \
            --token $GITHUB_TOKEN \
            --publish \
            --dir ./releases/${{ matrix.rid }}
```

### 9.2 In-App Auto-Update Engine
The backend integrates `Velopack` directly into its lifecycle, enabling it to pull updates seamlessly from GitHub Releases:

1. **Early Lifecycle Hook in `Program.cs`**:
   Must execute before any DI or ASP.NET Core host initialization:
   ```csharp
   // Velopack startup hook handles --velo-install, --velo-update, --velo-restart, etc.
   VelopackApp.Build().Run();
   ```

2. **Update Service & Background Checker**:
   `VelopackUpdateService` queries the configured GitHub repository via `UpdateManager(new GithubUpdateSource(...))`:
   ```csharp
   public class VelopackUpdateService : IUpdateService
   {
       private readonly ILogger<VelopackUpdateService> _logger;
       private readonly IConfiguration _config;

       public VelopackUpdateService(ILogger<VelopackUpdateService> logger, IConfiguration config)
       {
           _logger = logger;
           _config = config;
       }

       public async Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken ct = default)
       {
           var repoUrl = _config["Velopack:GitHubRepoUrl"] ?? "https://github.com/eragonwien/media-storage";
           var source = new GithubUpdateSource(repoUrl, accessToken: null, prerelease: false);
           var mgr = new UpdateManager(source);

           if (!mgr.IsInstalled)
           {
               _logger.LogInformation("Velopack is not installed in portable/packaged mode. Skipping update check.");
               return new UpdateCheckResult(IsAvailable: false, CurrentVersion: "dev", NewVersion: null);
           }

           var newVersion = await mgr.CheckForUpdatesAsync();
           if (newVersion == null)
           {
               return new UpdateCheckResult(IsAvailable: false, CurrentVersion: mgr.CurrentVersion?.ToFullString() ?? "unknown", NewVersion: null);
           }

           return new UpdateCheckResult(
               IsAvailable: true,
               CurrentVersion: mgr.CurrentVersion?.ToFullString() ?? "unknown",
               NewVersion: newVersion.TargetFullRelease.Version.ToFullString()
           );
       }

       public async Task<bool> DownloadAndApplyUpdateAsync(CancellationToken ct = default)
       {
           var repoUrl = _config["Velopack:GitHubRepoUrl"] ?? "https://github.com/eragonwien/media-storage";
           var source = new GithubUpdateSource(repoUrl, accessToken: null, prerelease: false);
           var mgr = new UpdateManager(source);

           if (!mgr.IsInstalled) return false;

           var newVersion = await mgr.CheckForUpdatesAsync();
           if (newVersion == null) return false;

           _logger.LogInformation("Downloading Velopack delta update {Version} from GitHub...", newVersion.TargetFullRelease.Version);
           await mgr.DownloadUpdatesAsync(newVersion);

           _logger.LogInformation("Applying update and restarting service...");
           mgr.ApplyUpdatesAndRestart(newVersion);
           return true;
       }
   }
   ```

3. **Minimal API Endpoints**:
   - `GET /api/system/update/check` -> returns current version, latest GitHub version, and whether update is available.
   - `POST /api/system/update/apply` -> downloads and triggers `ApplyUpdatesAndRestart`.
   - Optional recurring background worker (`VelopackUpdateBackgroundWorker`) periodically checking for new releases.

### 9.3 Linux Systemd Service Configuration
When deployed as a Linux systemd service (e.g. Raspberry Pi / Home Server), `Restart=always` ensures that when Velopack replaces binaries and terminates the process, systemd cleanly and immediately restarts the updated backend:
```ini
[Unit]
Description=Media Storage Backend API
After=network.target

[Service]
Type=simple
User=mediastorage
WorkingDirectory=/opt/mediastorage/current
ExecStart=/opt/mediastorage/current/MediaStorage.Api
Restart=always
RestartSec=5
KillSignal=SIGINT
SyslogIdentifier=mediastorage-api
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=DOTNET_PRINT_TELEMETRY_MESSAGE=false

[Install]
WantedBy=multi-user.target
```

### 9.4 Disaster Recovery Script (`scripts/rebuild-db-from-storage.sh`)
```bash
#!/bin/bash
# Rebuilds the SQLite database from disk in case of database loss or corruption
STORAGE_ROOT="/var/data/mediastorage/users"
DB_PATH="/var/data/mediastorage/db/mediastorage.db"

echo "Scanning $STORAGE_ROOT to rebuild SQLite database at $DB_PATH..."
/opt/mediastorage/current/MediaStorage.Api --rebuild-index --storage "$STORAGE_ROOT" --db "$DB_PATH"
echo "Database successfully reconstructed from filesystem hierarchy!"
```

---

## 10. Phased Step-by-Step Implementation Roadmap

```mermaid
flowchart LR
    P1["Phase 1:\nShared Contracts & Protos"] --> P2["Phase 2:\nBackend Auth & Storage Engine"]
    P2 --> P3["Phase 3:\nAndroid Auth & Data Layer"]
    P3 --> P4["Phase 4:\nAndroid Sync Engine"]
    P4 --> P5["Phase 5:\nAndroid Compose UI"]
    P5 --> P6["Phase 6:\nBlazor Web Management"]
    P6 --> P7["Phase 7:\nVelopack Packaging & Auto-Update"]
```

### Phase 1: Shared Core & gRPC Contracts
* [x] Create `src/backend/MediaStorage.Shared` class library.
* [x] Define `Protos/discovery.proto`, `Protos/sync.proto`, and `Protos/media.proto`.
* [x] Ensure proto methods and models include user and device references.
* [x] Configure Grpc.Tools in C# to compile protobuf stubs.

### Phase 2: Backend Google Authentication & Storage Engine
* [x] Initialize `MediaStorage.Api` project with .NET 10.
* [x] Configure JWT Bearer authentication against `https://accounts.google.com`.
* [x] Implement `IUserContext` to extract verified `sub` and `email` claims from `ServerCallContext`.
* [x] Initialize SQLite database schema (`Users`, `Devices`, `MediaFiles` with `UQ_User_ContentHash`).
* [x] Implement `IStorageManager`:
  * Resolves paths to `/users/{userEmail}/media/{YYYY}/{MM}/{hash_prefix_2}/{file_hash}.{ext}`.
* [x] Implement `SyncServiceImpl` with `[Authorize]`:
  * `CheckCandidates` scoped to current user.
  * `UploadMedia` chunked streaming writer writing to user directory.
* [x] Implement `MediaServiceImpl` with `[Authorize]`:
  * `GetMediaFeed` querying only caller's media sorted by `CreationDateUtc DESC`.
* [x] Implement `--rebuild-index` CLI mode for disaster recovery from filesystem.

### Phase 3: Android Google Auth & Data Layer
* [x] Update `src/mobileapp/gradle/libs.versions.toml` with:
  * Google Credential Manager (`androidx.credentials`, `googleid`).
  * Room, WorkManager, gRPC-OkHttp, Protobuf, Coil.
* [x] Implement `GoogleAuthManager` handling Google Sign-In and Token retrieval.
* [x] Implement Room Database:
  * `SyncedFolderEntity`: stores picked SAF tree URIs.
  * `LocalMediaFingerprintEntity`: stores URI, LastModified, FileSize, xxHash64, UserEmail.
* [x] Configure Bearer authentication using standard gRPC `CallCredentials` / default `Authorization` header (`Authorization: Bearer <id_token>`) compatible with .NET backend.
* [x] Implement `FastHashUtil` (xxHash64 pure Kotlin / BLAKE3).
* [x] Implement `NetworkDiscoveryManager` using Android `NsdManager` and fallback manual host config.

### Phase 4: Android Background Sync Engine
* [x] Implement `MediaScannerHelper` reading metadata (Capture Date via EXIF / MediaStore).
* [x] Implement `SyncWorker` (`CoroutineWorker`):
  * Foreground notification with live percentage bar `[###-----] 35%`.
  * Cancel action handler via `PendingIntent`.
  * Candidate batching and difference check via `SyncService.CheckCandidates`.
  * 64KB chunked streaming upload via `SyncService.UploadMedia`.

### Phase 5: Android Jetpack Compose UI
* [x] **Login Screen**:
  * Clean Material 3 screen with "Sign in with Google" button.
  * Displays user profile after login with "Sign out" option.
* [x] **Settings Screen**:
  * Dynamic host config (IP/Port), mDNS scan, "Test Connection" ping button.
* [x] **Folder Picker & Sync Screen**:
  * List of picked folders via SAF `OpenDocumentTree`.
  * "Sync Now" button per folder and "Sync All" button.
* [x] **Gallery Screen**:
  * Sticky date headers sorted by authentic creation date.
  * Asynchronous thumbnail grid via Coil.
  * Fullscreen photo zoom viewer and ExoPlayer video player.

### Phase 6: Blazor Management Web App
* [x] Integrate interactive Blazor Web UI and Google OAuth into unified `MediaStorage.Api` service.
* [x] User Dashboard: Total space, per-user storage distribution.
* [x] User Media Explorer: Browse media by user with creation date sorting.
* [x] Disaster Recovery Status: Verify files on disk against database records.

### Phase 7: Velopack Packaging, GitHub Releases & Deployment Automation
* [x] Add `Velopack` NuGet package to `MediaStorage.Api.csproj`.
* [x] Integrate `VelopackApp.Build().Run()` early hook at top of `Program.cs`.
* [x] Implement `IVelopackUpdateService` with GitHub Releases source (`GithubUpdateSource`) and update check/apply endpoints.
* [x] Create `.github/workflows/release-backend.yml` GitHub Actions matrix workflow (`linux-arm64`, `linux-x64`, `win-x64`) with `vpk pack` and `vpk upload github`.
* [x] Create `scripts/setup-systemd-service.sh` configured with `Restart=always` for zero-downtime Velopack updates.
* [x] Implement `scripts/rebuild-db-from-storage.sh`.

---

## 11. Verification & Quality Gates Checklist

| Component | Test / Verification Scenario | Expected Outcome |
| :--- | :--- | :--- |
| **Google Authentication** | Send gRPC request without token or with expired token | Backend returns `StatusCode.Unauthenticated`; Android automatically prompts token refresh or sign-in. |
| **User Segregation on Disk** | Upload media for `alice@gmail.com` and `bob@gmail.com` | Backend creates `/users/alice@gmail.com/media/...` and `/users/bob@gmail.com/media/...`. Files are physically segregated. |
| **Velopack Auto-Update** | Trigger update check against GitHub Releases; download delta and apply | Process gracefully applies delta update, restarts via systemd, and boots with new release version without data loss. |
| **Disaster Recovery (DB Loss)** | Delete `mediastorage.db` and run rebuild script | Script scans `/users/*`, identifies user from directory name, extracts EXIF creation date, and restores DB with 100% integrity. |
| **Phone Switch Continuity** | Log in on a second Android device with the same Google account | Gallery immediately displays all previously uploaded media sorted by creation date without transferring files between devices. |
| **Deduplication** | Run sync on folder with 1,000 photos; immediately press sync again | First sync uploads 1,000 files; second sync verifies hashes and uploads 0 files within seconds. |
| **Low-Spec Server** | Upload 4GB of 4K video while monitoring server RAM and CPU | Direct stream-to-disk keeps server RAM < 100MB; no out-of-memory errors on low-spec device. |
| **Notification** | Background app during active sync | Foreground notification updates progress percentage continuously (`Uploading 45% (45/100)`) and dismisses on completion. |
