# Media Storage - Agent Guidelines & Project Instructions

## Project Overview
- **Application**: Media Storage
- **Package / Namespace**: `dev.eragonwien.mediastorage`
- **Platform**: Android (minSdk: 26, compileSdk/targetSdk: 37)
- **Tech Stack**: Kotlin 2.2+, Jetpack Compose, Material 3, Android Gradle Plugin 9.5+

---

## Agent Operational Rules & Constraints

### 1. Build and Test Restrictions
- **DO NOT build the project**: Do not run Gradle build tasks (e.g. `gradle_build`, `assembleDebug`, `./gradlew build`, etc.) automatically.
- **DO NOT run tests**: Do not invoke test tasks or test runners. The user handles all building and testing manually.

### 2. Git & Version Control
- **Git Commit**: Allowed. Always write clear, conventional commit messages.
- **Git Push**: **FORBIDDEN**. Do not execute `git push` or push changes to any remote repository under any circumstances.

### 3. Sub-Agent Restrictions
- **NO SPAWNING OF SUB-AGENTS**: Do not delegate tasks or invoke sub-agents.
- All tasks, investigations, and edits must be handled directly by the single primary agent sequentially.

### 4. Command Execution & Token Conservation
- When executing terminal or shell commands, prioritize compact and non-verbose output flags to conserve context tokens.
- Avoid passing verbose flags (e.g. avoid `-v`, `--verbose`, `--debug`, `--info`, `-X`).
- Prefer summarizing command results concisely rather than dumping large raw outputs into chat.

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
