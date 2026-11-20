# Media Storage - Agent Guidelines & Workspace Instructions

## Project Overview
**Media Storage** is a self-hosted, lightweight, resilient media storage and synchronization platform consisting of:
- **Backend (`src/backend`)**: .NET 10 Minimal API + gRPC core service with SQLite (EF Core with WAL mode) for metadata/indexing, structured per-user storage, and Google JWT authentication.
- **Mobile Client (`src/mobileapp`)**: Android native application built with Kotlin, Jetpack Compose, Material 3, and WorkManager for background delta syncs with real-time progress.
- **Shared Contracts (`src/backend/MediaStorage.Shared`)**: Protobuf service definitions (`sync.proto`, `media.proto`, `discovery.proto`) mirrored in `src/mobileapp/app/src/main/proto/`.
- **Master Architecture Plan**: Detailed specification in `plans/01-media-sync-and-storage-master-plan.md`.

---

## Agent Operational Rules & Constraints

### 1. Git & Version Control
- **Git Commit**: Allowed. Always write clear, conventional commit messages (e.g., `feat:`, `fix:`, `refactor:`, `chore:`, `docs:`).
- **Git Push**: **FORBIDDEN**. Never execute `git push` or push changes to any remote repository under any circumstances.

### 2. Sub-Agent Restrictions
- **NO SPAWNING OF SUB-AGENTS**: Do not delegate tasks or invoke sub-agents.
- All tasks, investigations, and edits must be handled directly by the primary agent sequentially.

### 3. Build and Test Restrictions
- **Android / Gradle**: DO NOT run Gradle build tasks (`gradle_build`, `assembleDebug`, `./gradlew build`, etc.) or Android test runners automatically. The user handles mobile building and testing manually.
- **Backend (.NET)**: `dotnet build` is permitted to verify compilation and syntax changes.

### 4. Command Execution & Token Conservation
- When executing terminal or shell commands, prioritize compact and non-verbose output flags to conserve context tokens.
- Avoid verbose flags (e.g., avoid `-v`, `--verbose`, `--debug`, `--info`, `-X`).
- Prefer summarizing command results concisely rather than dumping large raw outputs into chat.

---

## Architecture & Code Conventions

### Backend (.NET 10 / ASP.NET Core)
- **Vertical Slice Architecture**: Organize endpoints and features under `Features/<FeatureName>/` (e.g., `Discovery`, `Media`, `Sync`).
- **Data & Storage**: EF Core with SQLite stored in OS-specific `Environment.SpecialFolder.LocalApplicationData`. Media files organized systematically per user (`/users/{email}/media/{YYYY}/{MM}/{hash_prefix_2}/{file_hash}.{ext}`).
- **Authentication**: Google JWT Bearer validation validating against `https://accounts.google.com` with configured Web and Android client IDs.
- **Protobuf / gRPC**: Protobuf contracts reside in `MediaStorage.Shared/Protos/`.

### Mobile (Android / Kotlin)
- **Package**: `dev.eragonwien.mediastorage`
- **SDK Targets**: `minSdk: 26`, `compileSdk/targetSdk: 37`
- Follow modern Android architecture guidelines:
  - Unidirectional Data Flow (UDF) with Jetpack Compose and `ViewModel`.
  - State hoisting for composables to maintain previewability and testability.
  - Kotlin Coroutines & `StateFlow` for reactive UI state.
  - Material 3 theming defined in `ui/theme/`.
  - Edge-to-edge support (`enableEdgeToEdge()`, proper inset handling).
