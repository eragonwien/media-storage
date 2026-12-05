#!/usr/bin/env bash
# Generates local Certificate Authority (CA) and server certificate with IP SAN for 192.168.0.120.
set -e

TARGET_IP="${1:-192.168.0.120}"
CERTS_DIR="certs"
mkdir -p "$CERTS_DIR"

echo "Generating Local Root CA..."
openssl req -x509 -new -nodes -newkey rsa:4096 -sha256 -days 3650 \
  -keyout "$CERTS_DIR/ca.key" -out "$CERTS_DIR/ca.crt" \
  -subj "/CN=MediaStorage Local Root CA/O=MediaStorage/OU=SelfHosted"

echo "Generating Server Private Key and CSR for IP $TARGET_IP..."
openssl req -new -nodes -newkey rsa:2048 \
  -keyout "$CERTS_DIR/server.key" -out "$CERTS_DIR/server.csr" \
  -subj "/CN=$TARGET_IP/O=MediaStorage/OU=Server"

echo "Creating OpenSSL SAN extension configuration..."
cat > "$CERTS_DIR/server.ext" <<EOF
basicConstraints = CA:FALSE
nsCertType = server
keyUsage = critical, digitalSignature, keyEncipherment
extendedKeyUsage = serverAuth
subjectAltName = @alt_names

[alt_names]
IP.1 = $TARGET_IP
IP.2 = 127.0.0.1
DNS.1 = localhost
EOF

echo "Signing Server Certificate with Local Root CA..."
openssl x509 -req -in "$CERTS_DIR/server.csr" -CA "$CERTS_DIR/ca.crt" -CAkey "$CERTS_DIR/ca.key" \
  -CAcreateserial -out "$CERTS_DIR/server.crt" -days 1825 -sha256 -extfile "$CERTS_DIR/server.ext"

echo "Exporting PKCS#12 bundle (server.pfx) for Kestrel..."
openssl pkcs12 -export -out "$CERTS_DIR/server.pfx" \
  -inkey "$CERTS_DIR/server.key" -in "$CERTS_DIR/server.crt" -certfile "$CERTS_DIR/ca.crt" \
  -passout pass:mediastorage

echo "Cleaning up temporary files..."
rm -f "$CERTS_DIR/server.csr" "$CERTS_DIR/server.ext"

echo "Verifying server certificate:"
openssl verify -CAfile "$CERTS_DIR/ca.crt" "$CERTS_DIR/server.crt"
openssl x509 -in "$CERTS_DIR/server.crt" -text -noout | grep -E "IP Address|DNS"

echo "Done! Certificates generated in $CERTS_DIR/"
