# Shared TLS Certificate & Trust Implementation Plan

## 1. Objective
Establish a reliable, zero-manual-setup HTTPS/TLS trust model between the **Media Storage Backend (`src/backend`)** and **Android Mobile App (`src/mobileapp`)** where:
- Both the backend and mobile app share a **single canonical certificate** (single source of truth, no drifting copies).
- The certificate is **automatically installed and configured on the backend during deployment** (`MediaStorage.Api install`, `setup-systemd-service.sh`, and Velopack releases).
- The mobile app is **pre-configured to trust this specific certificate** for all HTTPS and gRPC-over-TLS traffic, enabling secure communication out of the box without users generating or manually installing self-signed certificates.

---

## 2. Audit of Existing Implementation
Commit `499177a` introduced initial local CA and TLS scaffolding across the repository. The table below summarizes what exists and how each piece will be handled:

| Component | Current State | Decision |
| :--- | :--- | :--- |
| `certs/` (root), `src/backend/MediaStorage.Api/certs/`, `src/mobileapp/app/src/main/res/raw/ca.crt` | Duplicate copies of `ca.crt`, `ca.key`, `server.crt`, `server.key`, `server.pfx` | **Refactor**: Keep one canonical certificate source and wire backend/mobile builds to reference or copy from it. |
| `scripts/generate-certs.ps1` & `scripts/generate-certs.sh` | Generates 4096-bit Root CA + 2048-bit server cert hardcoded to `192.168.0.102` | **Reuse / Refine**: Keep as optional rotation/regeneration tooling; remove hardcoded single-IP assumptions where appropriate. |
| `src/backend/MediaStorage.Api/appsettings.json` & `Program.cs` | Kestrel HTTPS on `0.0.0.0:5001` with `certs/server.pfx` and relative path resolution | **Reuse / Harden**: Ensure deployed Velopack/systemd paths and permissions work seamlessly. |
| `CliServiceManager.cs` & `scripts/setup-systemd-service.sh` | Registers systemd service, but does **not** install/trust `ca.crt` in OS trust store or configure cert permissions | **Implement**: Add deployment-time CA trust installation, uninstall cleanup, and HTTPS-aware status checks. |
| `SslContextHelper.kt`, `GrpcClientProvider.kt`, `network_security_config.xml` | Loads `R.raw.ca` into an in-memory `KeyStore` / `TrustManager` and configures Android network security | **Reuse / Refine**: Bind to the single shared certificate and ensure hostname/IP verification works cleanly for LAN discovery. |

---

## 3. Implementation Phases (Backend First, Then Mobile App)

### Phase 1: Single Shared Certificate Source & Backend Packaging
**Goal**: Eliminate duplicate certificate copies and ensure the backend build/release pipeline packages the single shared certificate reliably.
- [x] Designate one canonical directory (e.g., `certs/` at the repository root) as the single source of truth for the shared certificate (`ca.crt` and `server.pfx`).
- [x] Update `src/backend/MediaStorage.Api/MediaStorage.Api.csproj` to include/copy the shared certificate files from the canonical source into the build/publish output (`certs/`), and remove redundant tracked copies in `src/backend/MediaStorage.Api/certs/` if superseded.
- [x] Verify `.github/workflows/release-backend.yml` (`dotnet publish` + `vpk pack`) includes the shared certificate in the Velopack release payload for `linux-arm64`, `linux-x64`, and `win-x64`.

### Phase 2: Backend Deployment-Time Certificate Installation & Kestrel HTTPS
**Goal**: Automatically install and trust the shared certificate on the backend host during deployment and ensure Kestrel serves HTTPS cleanly.
- [x] Update `CliServiceManager.cs` (`HandleInstallAsync`) to:
  - Install the shared `ca.crt` into the host OS trusted root store on Linux (`/usr/local/share/ca-certificates/mediastorage-ca.crt` + `update-ca-certificates`).
  - Ensure the deployed `server.pfx` / `certs/` directory has the correct ownership (`mediastorage:mediastorage`) and restrictive file permissions (`chmod 640` / `600`).
- [x] Update `CliServiceManager.cs` (`HandleUninstallAsync`) to remove the installed CA certificate from `/usr/local/share/ca-certificates/` and refresh the trust store (`update-ca-certificates --fresh` or `update-ca-certificates`).
- [x] Update `scripts/setup-systemd-service.sh` so both the delegated CLI path (`$API_BIN install`) and the fallback shell path install the certificate and set permissions consistently.
- [x] Update `CliServiceManager.cs` (`HandleStatusAsync`) and `Program.cs` certificate path resolution so HTTPS (`https://localhost:5001` / configured Kestrel endpoint) is used and verified cleanly in service mode.

### Phase 3: Mobile App Shared Certificate Trust Configuration
**Goal**: Configure `src/mobileapp` to consume the single shared certificate and trust it for all HTTPS and gRPC-over-TLS connections.
- [x] Configure `src/mobileapp/app/build.gradle.kts` (or Gradle resource/copy task) to pull the shared certificate directly from the canonical `certs/` source into generated/raw resources so the mobile app never drifts from the backend cert.
- [x] Review and update `SslContextHelper.kt` and `GrpcClientProvider.kt` to ensure:
  - TLS trusts **this specific shared certificate** (pinning / dedicated `X509TrustManager` scoped to the shared cert).
  - Connections to LAN-discovered backend IPs/hostnames succeed without requiring users to generate or install custom certificates on the device.
- [x] Review and update `network_security_config.xml` so HTTPS traffic (e.g., Coil/HTTP endpoints if used) trusts the shared certificate cleanly without hardcoded stale IPs.

### Phase 4: Verification & Cleanup
**Goal**: Validate the end-to-end HTTPS flow and clean up any leftover artifacts.
- [x] Remove any redundant/legacy cert files or unused plaintext fallbacks that are no longer needed.
- [x] Add a concise deployment & verification checklist covering:
  - Backend deployment (`install` / `setup-systemd-service.sh`) installing the cert and serving HTTPS on port `5001`.
  - Mobile app connecting over HTTPS/gRPC to the backend using the shared cert.

---

## 4. Deployment & Verification Checklist

1. **Backend Build & Publish**:
   - Confirm `certs/ca.crt` and `certs/server.pfx` are copied into `certs/` in the build/publish output (`MediaStorage.Api.csproj`).
2. **Backend Deployment (Linux systemd)**:
   - Run `sudo ./MediaStorage.Api install` (or `sudo ./scripts/setup-systemd-service.sh`).
   - Verify `/usr/local/share/ca-certificates/mediastorage-ca.crt` (or `/etc/pki/ca-trust/source/anchors/mediastorage-ca.crt`) is installed and `certs/server.pfx` has `640` permissions owned by `mediastorage`.
   - Start the service (`sudo systemctl start mediastorage`) and run `./MediaStorage.Api status` to confirm `https://localhost:5001/health` responds with HTTP 200.
3. **Mobile App HTTPS / gRPC Verification**:
   - Build the Android app; confirm Gradle `syncSharedCert` populates `generated/sharedCertRes/raw/ca.crt` from `certs/ca.crt`.
   - Launch the app with TLS enabled (`useTls = true`, port `5001`) against the backend LAN IP and verify **Test Connection** / sync succeeds over HTTPS without installing any user/self-signed certificate on the device.
