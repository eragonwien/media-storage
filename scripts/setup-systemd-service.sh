#!/bin/bash
# Installs and configures systemd service for MediaStorage.Api with Restart=always for zero-downtime Velopack updates.
set -e

SERVICE_NAME="mediastorage-api"
SERVICE_FILE="/etc/systemd/system/${SERVICE_NAME}.service"
INSTALL_DIR="/opt/mediastorage/current"
DATA_DIR="/var/data/mediastorage"
USER_NAME="mediastorage"

echo "Setting up Media Storage systemd service..."

# Create service user if it does not exist
if ! id -u "$USER_NAME" >/dev/null 2>&1; then
    echo "Creating system user $USER_NAME..."
    useradd -r -s /bin/false -d "$INSTALL_DIR" "$USER_NAME"
fi

# Ensure directories exist with correct permissions
mkdir -p "$INSTALL_DIR"
mkdir -p "$DATA_DIR/users"
mkdir -p "$DATA_DIR/db"
chown -R "$USER_NAME":"$USER_NAME" "$INSTALL_DIR" "$DATA_DIR"

# Write systemd unit file
cat <<EOF > "$SERVICE_FILE"
[Unit]
Description=Media Storage Backend API
After=network.target

[Service]
Type=simple
User=${USER_NAME}
WorkingDirectory=${INSTALL_DIR}
ExecStart=${INSTALL_DIR}/MediaStorage.Api
Restart=always
RestartSec=5
KillSignal=SIGINT
SyslogIdentifier=${SERVICE_NAME}
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=DOTNET_PRINT_TELEMETRY_MESSAGE=false
Environment=Storage__BasePath=${DATA_DIR}/users
Environment=Storage__DatabasePath=${DATA_DIR}/db/mediastorage.db

[Install]
WantedBy=multi-user.target
EOF

chmod 644 "$SERVICE_FILE"
systemctl daemon-reload
systemctl enable "$SERVICE_NAME"

echo "Systemd service $SERVICE_NAME installed successfully."
echo "Start with: sudo systemctl start $SERVICE_NAME"
echo "Check status with: sudo systemctl status $SERVICE_NAME"
