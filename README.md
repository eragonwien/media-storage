# Media Storage

A lightweight, resilient, self-hosted media storage and background synchronization system.

## Overview

Media Storage enables mobile devices to securely authenticate via Google Identity, perform delta media syncs in the background with real-time percentage progress, deduplicate media on-device prior to upload, and store files systematically organized by user and capture date. It includes a built-in interactive Blazor management web dashboard and media explorer.

## Linux Installation

### 1. Download the AppImage

Download the latest AppImage for your CPU architecture (`linux-x64` or `linux-arm64`) from [GitHub Releases](https://github.com/eragonwien/media-storage/releases/latest):

```bash
# For x64 Linux:
curl -L -o MediaStorage.Api.AppImage \
  https://github.com/eragonwien/media-storage/releases/latest/download/MediaStorage.Api-linux-x64.AppImage

# For ARM64 Linux (e.g. Raspberry Pi 4/5):
curl -L -o MediaStorage.Api.AppImage \
  https://github.com/eragonwien/media-storage/releases/latest/download/MediaStorage.Api-linux-arm64.AppImage

chmod +x MediaStorage.Api.AppImage
```

### 2. Extract to Installation Directory

Extract the AppImage into `/opt/mediastorage/current`:

```bash
./MediaStorage.Api.AppImage --appimage-extract
sudo mkdir -p /opt/mediastorage/current
sudo cp -r squashfs-root/usr/bin/. /opt/mediastorage/current/
rm -rf squashfs-root
sudo chmod +x /opt/mediastorage/current/MediaStorage.Api
```

### 3. Register as a Systemd Service

From your installation directory (e.g., `/opt/mediastorage/current`), run the `install` command with root/sudo privileges:

```bash
cd /opt/mediastorage/current
sudo ./MediaStorage.Api install
```

Optionally, create a symlink in `/usr/local/bin` so you can run `mediastorage` from any directory:

```bash
sudo ln -s /opt/mediastorage/current/MediaStorage.Api /usr/local/bin/mediastorage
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

### 4. Service Control Commands

| Command | Description |
|---|---|
| `sudo mediastorage start` | Starts the background systemd service (`systemctl start mediastorage`) |
| `sudo mediastorage stop` | Gracefully stops the service (`systemctl stop mediastorage`) |
| `mediastorage status` | Displays systemd service state, recent logs, and probes the local HTTP/gRPC health check |
| `sudo mediastorage update` | Downloads the latest GitHub release, updates binaries in-place, and restarts the service |
| `mediastorage check-update` | Checks for a newer release via Velopack (when running in packaged/installed mode) |

### 5. Autostart Configuration

Configure whether the service automatically launches when the host boots up:

```bash
# Enable autostart on system boot
sudo mediastorage autostart on

# Disable autostart on system boot
sudo mediastorage autostart off
```

### 6. Updating the Service

To update an existing Linux installation to the latest GitHub release and automatically restart the systemd service:

```bash
sudo mediastorage update
```

The updater checks the latest release feed for your architecture (`linux-x64` or `linux-arm64`), downloads and extracts the new AppImage, stops the service, replaces the binaries while preserving your media files, database, and systemd unit, and restarts the service.

Optional flags:
- `--force`: Reinstalls the latest release even if the current `.version` already matches.
- `--service-name <name>`: Targets a custom systemd service name (default: `mediastorage`).

### 7. Uninstalling the Service

To remove the service registration from systemd:

```bash
# Uninstalls service, preserving media files and SQLite database
sudo mediastorage uninstall

# Uninstalls service AND purges all stored media files and the database
sudo mediastorage uninstall --purge
```

### 8. Verify Deployment & Ports

By default (`appsettings.json`), Kestrel listens on:
- **HTTP**: `http://0.0.0.0:5000`
- **HTTPS**: `https://0.0.0.0:5001` (uses `certs/server.pfx` relative to the working directory)

```bash
# Check service status and health probe
mediastorage status

# Or query the HTTP health endpoint directly
curl http://localhost:5000/health

# Follow live systemd logs
sudo journalctl -u mediastorage -f
```

### 9. Verify from Another PC / Client on the Network

The bundled TLS certificate (`certs/server.pfx`) is issued for a fixed IP SAN of `192.168.0.120` (along with `127.0.0.1` and `localhost`; see [`scripts/generate-certs.sh`](scripts/generate-certs.sh)).

- **If your server IP is `192.168.0.120`**, both HTTP and HTTPS match the certificate out of the box.
- **If your server has a different LAN IP**, HTTP (`:5000`) works directly, while strict HTTPS (`:5001`) verification requires regenerating the certificate for your IP (`./scripts/generate-certs.sh <SERVER_IP>`), replacing `/opt/mediastorage/current/certs/`, and restarting the service.

From another machine on the same network:

```bash
# HTTP health check
curl http://192.168.0.120:5000/health

# HTTPS health check (verifying against the shared CA certificate)
curl --cacert /path/to/ca.crt https://192.168.0.120:5001/health

# Quick HTTPS check skipping certificate/IP validation
curl -k https://<SERVER_IP>:5001/health
```

If the connection times out (while `localhost:5000` works on the server), your firewall is likely blocking incoming traffic on ports `5000` and `5001`. On the Linux server, verify the listening sockets and open both ports:

```bash
# 1. Confirm Kestrel is listening on 0.0.0.0:5000 and 0.0.0.0:5001
ss -tlnp | grep -E '5000|5001'

# 2. Check and allow ports with ufw
sudo ufw status
sudo ufw allow 5000,5001/tcp

# Or, if ufw is not installed/active, inspect nftables or iptables:
sudo nft list ruleset
# sudo iptables -L -n
```

---

## Windows Installation

Download the latest Windows release (`x64`) from [GitHub Releases](https://github.com/eragonwien/media-storage/releases/latest):

### Option A: Installer (Recommended)
1. Download [`MediaStorage.Api-win-x64-Setup.exe`](https://github.com/eragonwien/media-storage/releases/latest/download/MediaStorage.Api-win-x64-Setup.exe).
2. Run `MediaStorage.Api-win-x64-Setup.exe` to install and launch `MediaStorage.Api` (supports Velopack in-place updates).

### Option B: Portable Archive
1. Download [`MediaStorage.Api-win-x64-Portable.zip`](https://github.com/eragonwien/media-storage/releases/latest/download/MediaStorage.Api-win-x64-Portable.zip).
2. Extract the archive to a folder of your choice and run `MediaStorage.Api.exe`.

### Verify Windows Deployment
Once running, the service listens on:
- Web Management Console: `http://localhost:5000/`
- Health check probe: `http://localhost:5000/health`
- HTTPS endpoint: `https://localhost:5001/` (uses `certs/server.pfx` relative to the working directory)
- gRPC Port: `http://localhost:5000`

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.
