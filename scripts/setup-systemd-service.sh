#!/bin/bash
# Installs and configures systemd service for MediaStorage (unified API + Web) with Restart=always for zero-downtime Velopack updates.
set -e

INSTALL_DIR="/opt/mediastorage/current"
API_BIN="${INSTALL_DIR}/MediaStorage.Api"

echo "Setting up Media Storage systemd service..."

if [ -f "$API_BIN" ]; then
    echo "Found $API_BIN, delegating to built-in CLI installer..."
    "$API_BIN" install
else
    SERVICE_NAME="mediastorage"
    SERVICE_FILE="/etc/systemd/system/${SERVICE_NAME}.service"
    DATA_DIR="/var/data/mediastorage"
    USER_NAME="mediastorage"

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

    if [ -d "${INSTALL_DIR}/certs" ]; then
        chmod 750 "${INSTALL_DIR}/certs"
        [ -f "${INSTALL_DIR}/certs/server.pfx" ] && chmod 640 "${INSTALL_DIR}/certs/server.pfx"
    fi

    # Install shared CA certificate into host OS trust store
    if [ -f "${INSTALL_DIR}/certs/ca.crt" ]; then
        if [ -d "/usr/local/share/ca-certificates" ]; then
            cp "${INSTALL_DIR}/certs/ca.crt" /usr/local/share/ca-certificates/mediastorage-ca.crt
            chmod 644 /usr/local/share/ca-certificates/mediastorage-ca.crt
            update-ca-certificates
        elif [ -d "/etc/pki/ca-trust/source/anchors" ]; then
            cp "${INSTALL_DIR}/certs/ca.crt" /etc/pki/ca-trust/source/anchors/mediastorage-ca.crt
            chmod 644 /etc/pki/ca-trust/source/anchors/mediastorage-ca.crt
            update-ca-trust
        fi
    fi

    # Write systemd unit file
    cat <<EOF > "$SERVICE_FILE"
[Unit]
Description=Media Storage Service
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
fi

echo "Systemd service installed successfully."
echo "Start with: sudo systemctl start mediastorage"
echo "Check status with: mediastorage status"
