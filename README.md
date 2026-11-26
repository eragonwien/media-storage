# Media Storage

A lightweight, resilient, self-hosted media storage and background synchronization system.

## Overview

Media Storage enables mobile devices to securely authenticate via Google Identity, perform delta media syncs in the background with real-time percentage progress, deduplicate media on-device prior to upload, and store files systematically organized by user and capture date. It includes a built-in interactive Blazor management web dashboard and media explorer.

### System Architecture

- **Backend (`src/backend`)**:
  - **Unified .NET 10 Service (`MediaStorage.Api`)**: Combines high-performance gRPC sync/media services, REST streaming & download endpoints, and interactive Blazor Server web management UI in a single deployment binary.
  - **Entity Framework Core with SQLite** (WAL mode enabled) for fast, zero-dependency metadata indexing.
  - Structured per-user storage (`/users/{email}/media/{YYYY}/{MM}/{hash_prefix_2}/{file_hash}.{ext}`).
  - Dual-mode authentication: Google JWT Bearer validation for mobile/gRPC clients and Cookie + Google OAuth for browser management sessions.
  - ImageSharp for on-the-fly WebP thumbnail generation.
  - Built-in Linux `systemd` (systemctl) service installer, status probe, process manager, and disaster recovery re-indexing CLI.
- **Mobile Client (`src/mobileapp`)**:
  - **Native Android App (Kotlin 2.2+, Jetpack Compose, Material 3)**
  - Android Credential Manager for Google Sign-In
  - WorkManager Foreground Service for background syncs
  - Local Room DB cache and on-device hash calculation (xxHash64 / BLAKE3)
  - Network Service Discovery (mDNS) & manual host configuration
- **Shared Contracts (`src/backend/MediaStorage.Shared`)**:
  - Shared Protobuf contracts (`discovery.proto`, `sync.proto`, `media.proto`) shared between backend and Android client.
- **Specifications & Roadmap**:
  - Detailed master architecture plan available in `plans/01-media-sync-and-storage-master-plan.md`.

## Project Structure

```text
media-storage/
├── GEMINI.md                         # Agent instructions & workspace rules
├── README.md                         # Project documentation
├── plans/
│   └── 01-media-sync-and-storage-master-plan.md
├── scripts/
│   ├── rebuild-db-from-storage.sh    # Disaster recovery database rebuild script
│   └── setup-systemd-service.sh      # Service registration script helper
└── src/
    ├── backend/
    │   ├── MediaStorage.slnx         # Solution file
    │   ├── MediaStorage.Shared/      # Protobuf definitions & shared models
    │   └── MediaStorage.Api/         # Unified .NET 10 gRPC + Web Management service
    └── mobileapp/                    # Android application (Kotlin + Jetpack Compose)
```

## Linux Installation & Systemd Service Management

The backend binary `MediaStorage.Api` includes built-in command-line tools to register, manage, autostart, and uninstall the program as a native Linux `systemd` service.

### 0. Obtain the Binary

You can obtain the `MediaStorage.Api` executable in either of two ways:

#### Option A: Publish from Source (`dotnet publish`)
If building from the source repository on Linux (or cross-compiling for Linux), publish a self-contained single directory or executable:

```bash
# For x64 Linux:
dotnet publish src/backend/MediaStorage.Api/MediaStorage.Api.csproj \
  -c Release \
  -r linux-x64 \
  --self-contained true \
  -o /opt/mediastorage/current

# For ARM64 Linux (e.g. Raspberry Pi 4/5):
dotnet publish src/backend/MediaStorage.Api/MediaStorage.Api.csproj \
  -c Release \
  -r linux-arm64 \
  --self-contained true \
  -o /opt/mediastorage/current
```

Ensure the output file has executable permissions:
```bash
chmod +x /opt/mediastorage/current/MediaStorage.Api
```

#### Option B: Download Pre-built Release
Download the latest pre-compiled archive for your CPU architecture (`linux-x64` or `linux-arm64`) from GitHub Releases, extract it into `/opt/mediastorage/current`, and mark it executable:

```bash
mkdir -p /opt/mediastorage/current
# Extract the downloaded release archive into /opt/mediastorage/current
chmod +x /opt/mediastorage/current/MediaStorage.Api
```

---

### 1. Register as a Systemd Service

From your installation directory (e.g., `/opt/mediastorage/current`), run the `install` command with root/sudo privileges:

```bash
cd /opt/mediastorage/current
sudo ./MediaStorage.Api install
```

#### Custom Storage and Options:

```bash
sudo ./MediaStorage.Api install \
  --storage /var/data/mediastorage/users \
  --db /var/data/mediastorage/db/mediastorage.db \
  --user mediastorage \
  --service-name mediastorage
```

The installer will:
- Automatically resolve the binary and working directory paths.
- Create the system user (`mediastorage`) and required data directories.
- Configure ownership and permissions.
- Create `/etc/systemd/system/mediastorage.service` with automatic restart (`Restart=always`).
- Reload systemd and enable the service.

### 2. Service Control Commands

| Command | Description |
|---|---|
| `sudo ./MediaStorage.Api start` | Starts the background systemd service (`systemctl start mediastorage`) |
| `sudo ./MediaStorage.Api stop` | Gracefully stops the service (`systemctl stop mediastorage`) |
| `./MediaStorage.Api status` | Displays systemd service state, recent logs, and probes the local HTTP/gRPC health check |

### 3. Autostart Configuration

Configure whether the service automatically launches when the host boots up:

```bash
# Enable autostart on system boot
sudo ./MediaStorage.Api autostart on

# Disable autostart on system boot
sudo ./MediaStorage.Api autostart off
```

### 4. Uninstalling the Service

To remove the service registration from systemd:

```bash
# Uninstalls service, preserving media files and SQLite database
sudo ./MediaStorage.Api uninstall

# Uninstalls service AND purges all stored media files and the database
sudo ./MediaStorage.Api uninstall --purge
```

---

## Getting Started (Development & Manual Execution)

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/)
- [Android Studio](https://developer.android.com/studio) (Ladybug or newer) & Android SDK (API 26-37)

### Building the Backend

```bash
dotnet build src/backend/MediaStorage.slnx
```

### Running the Server Locally

```bash
dotnet run --project src/backend/MediaStorage.Api
```

- Web Management Console: `http://localhost:5000/`
- Health check probe: `http://localhost:5000/health`
- gRPC Port: `http://localhost:5000` (supports reflection via `Grpc.AspNetCore.Server.Reflection`)

### Disaster Recovery Re-Indexing

If the database is lost or corrupted, reconstruct all records directly from the filesystem hierarchy:

```bash
./MediaStorage.Api rebuild-index [--storage /var/data/mediastorage/users] [--db /var/data/mediastorage/db/mediastorage.db]
```

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.
