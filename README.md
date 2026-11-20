# Media Storage

A lightweight, resilient, self-hosted media storage and background synchronization system.

## Overview

Media Storage enables mobile devices to securely authenticate via Google Identity, perform delta media syncs in the background with real-time percentage progress, deduplicate media on-device prior to upload, and store files systematically organized by user and capture date.

### System Architecture

- **Backend (`src/backend`)**:
  - **.NET 10 Minimal API + gRPC Core Service**
  - **Entity Framework Core with SQLite** (WAL mode enabled) for fast metadata indexing
  - Structured per-user storage (`/users/{email}/media/{YYYY}/{MM}/{hash_prefix_2}/{file_hash}.{ext}`)
  - Google JWT Bearer Token validation
  - SkiaSharp / ImageSharp for thumbnail generation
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
└── src/
    ├── backend/
    │   ├── MediaStorage.slnx         # Solution file
    │   ├── MediaStorage.Shared/      # Protobuf definitions & shared models
    │   └── MediaStorage.Api/         # .NET 10 gRPC + Minimal API backend
    └── mobileapp/                    # Android application (Kotlin + Jetpack Compose)
```

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/)
- [Android Studio](https://developer.android.com/studio) (Ladybug or newer) & Android SDK (API 26-37)

### Building the Backend

```bash
dotnet build src/backend/MediaStorage.slnx
```

### Running the Backend

```bash
dotnet run --project src/backend/MediaStorage.Api
```

Health check endpoint: `http://localhost:5000/health`

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.
