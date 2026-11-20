# Media Storage - Agent Guidelines & Project Instructions

## Project Overview
- **Application**: Media Storage
- **Package / Namespace**: `dev.eragonwien.mediastorage`
- **Platform**: Android (minSdk: 26, compileSdk/targetSdk: 37)
- **Tech Stack**: Kotlin 2.2+, Jetpack Compose, Material 3, Android Gradle Plugin 9.5+

---

## Agent Operational Rules & Constraints

### 1. Build, Test & Run Restrictions
- **DO NOT build, test, or run the project or solution**: Never execute build commands (`gradle_build`, `assembleDebug`, `./gradlew build`, etc.), test runners, or run the application automatically. The user handles all building, running, and testing manually.

### 2. Git & Version Control
- **Git Commit**: Allowed. Always write clear, conventional commit messages (e.g., `feat:`, `fix:`, `refactor:`, `chore:`, `docs:`).
- **Git Push**: **STRICTLY FORBIDDEN**. Never execute `git push` or push changes or commits to any remote repository under any circumstances.

### 3. Sub-Agent Restrictions
- **NO SPAWNING OF SUB-AGENTS**: Do not delegate tasks or invoke sub-agents.
- All tasks, investigations, and edits must be handled directly by the single primary agent sequentially.

### 4. Output Reading & Token Conservation
- When reading output (logs, command output, terminal responses, files), always read non-verbose, targeted output to reduce token usage.
- When executing terminal or shell commands, prioritize compact and non-verbose flags; avoid verbose flags (e.g., avoid `-v`, `--verbose`, `--debug`, `--info`, `-X`).
- Prefer summarizing command results concisely rather than dumping large raw outputs into chat.

### 5. Code Generation & File Formatting
- **Line Endings & Encoding**: Always generate code, configuration, and text files with **CRLF** (`\r\n`) line endings and **UTF-8** encoding.

---

## Architecture & Code Conventions

### Architecture & Patterns
- Follow modern Android architecture guidelines:
  - Unidirectional Data Flow (UDF) with Compose and `ViewModel`.
  - State hoisting for composables to maintain previewability and testability.
  - Kotlin Coroutines & `StateFlow` for asynchronous work and reactive UI state.

### Code Style
- Use idiomatic Kotlin conventions.
- Maintain Material 3 theming defined in `ui/theme/`.
- Ensure edge-to-edge support is respected (`enableEdgeToEdge()`, proper inset handling).
- All new files and symbols should use standard Android/Kotlin naming conventions.
