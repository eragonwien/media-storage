# Media Storage - Agent Guidelines & Workspace Instructions

## Project Overview
**Media Storage** is a self-hosted, lightweight, resilient media storage and synchronization platform consisting of:
- **Backend (`src/backend`)**: .NET 10 Minimal API + gRPC core service with SQLite (EF Core with WAL mode) for metadata/indexing, structured per-user storage, and Google JWT authentication.
- **Mobile Client (`src/mobileapp`)**: Android native application built with Kotlin, Jetpack Compose, Material 3, and WorkManager for background delta syncs with real-time progress.
- **Shared Contracts (`src/backend/MediaStorage.Shared`)**: Protobuf service definitions (`sync.proto`, `media.proto`, `discovery.proto`) mirrored in `src/mobileapp/app/src/main/proto/`.
- **Master Architecture Plan**: Detailed specification in `plans/01-media-sync-and-storage-master-plan.md`.

---

## Agent Operational Rules & Constraints

### 1. Build, Test & Run Restrictions
- **DO NOT build, test, or run the project or solution**: Never execute build commands (`dotnet build`, `dotnet run`, `gradle_build`, `assembleDebug`, `./gradlew build`, etc.), test runners, or start services/applications automatically across backend or mobile. The user handles all building, running, and testing manually.

### 2. Git & Version Control
- **Git Commit**: Allowed. Always write clear, conventional commit messages (e.g., `feat:`, `fix:`, `refactor:`, `chore:`, `docs:`).
- **Git Push**: **STRICTLY FORBIDDEN**. Never execute `git push` or push changes or commits to any remote repository under any circumstances.

### 3. Sub-Agent Restrictions
- **NO SPAWNING OF SUB-AGENTS**: Do not delegate tasks or invoke sub-agents.
- All tasks, investigations, and edits must be handled directly by the primary agent sequentially.

### 4. Output Reading & Token Conservation
- When reading output (logs, command output, terminal responses, files), always read non-verbose, targeted output to reduce token usage.
- When executing terminal or shell commands, prioritize compact and non-verbose flags; avoid verbose flags (e.g., avoid `-v`, `--verbose`, `--debug`, `--info`, `-X`).
- Prefer summarizing command results concisely rather than dumping large raw outputs into chat.

### 5. Code Generation & File Formatting
- **Line Endings & Encoding**: Always generate code, configuration, and text files with **CRLF** (`\r\n`) line endings and **UTF-8** encoding.

---

## Architecture & Code Conventions

### Backend (.NET 10 / ASP.NET Core)
- **Vertical Slice Architecture**: Organize endpoints and features under `Features/<FeatureName>/` (e.g., `Discovery`, `Media`, `Sync`).
- **Data & Storage**: EF Core with SQLite stored in OS-specific `Environment.SpecialFolder.LocalApplicationData`. Media files organized systematically per user (`/users/{email}/media/{YYYY}/{MM}/{hash_prefix_2}/{file_hash}.{ext}`).
- **Authentication**: Google JWT Bearer validation against `https://accounts.google.com` with configured Web and Android client IDs.
- **Protobuf / gRPC**: Protobuf contracts reside in `MediaStorage.Shared/Protos/`.

### Mobile (Android / Kotlin)
- **Application**: Media Storage
- **Package / Namespace**: `dev.eragonwien.mediastorage`
- **Platform & SDK Targets**: Android (`minSdk: 26`, `compileSdk/targetSdk: 37`)
- **Tech Stack**: Kotlin 2.2+, Jetpack Compose, Material 3, Android Gradle Plugin 9.5+, WorkManager
- Follow modern Android architecture guidelines:
  - Unidirectional Data Flow (UDF) with Jetpack Compose and `ViewModel`.
  - State hoisting for composables to maintain previewability and testability.
  - Kotlin Coroutines & `StateFlow` for asynchronous work and reactive UI state.
  - Material 3 theming defined in `ui/theme/`.
  - Edge-to-edge support (`enableEdgeToEdge()`, proper inset handling).
  - Use idiomatic Kotlin conventions and standard Android naming conventions for all new files and symbols.
