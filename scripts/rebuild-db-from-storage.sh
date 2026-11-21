#!/bin/bash
# Rebuilds the SQLite database from disk in case of database loss or corruption
set -e

STORAGE_ROOT="${1:-/var/data/mediastorage/users}"
DB_PATH="${2:-/var/data/mediastorage/db/mediastorage.db}"
API_BIN="${3:-/opt/mediastorage/current/MediaStorage.Api}"

echo "Scanning $STORAGE_ROOT to rebuild SQLite database at $DB_PATH..."
if [ ! -f "$API_BIN" ]; then
    echo "Warning: $API_BIN not found at default location. Attempting dotnet run fallback if in source repo..."
    dotnet run --project src/backend/MediaStorage.Api/MediaStorage.Api.csproj -- --rebuild-index --storage "$STORAGE_ROOT" --db "$DB_PATH"
else
    "$API_BIN" --rebuild-index --storage "$STORAGE_ROOT" --db "$DB_PATH"
fi
echo "Database successfully reconstructed from filesystem hierarchy!"
