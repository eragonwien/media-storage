<#
.SYNOPSIS
Generates local Certificate Authority (CA) and server certificate with IP SAN for 192.168.0.102.
#>
param(
    [string]$TargetIp = "192.168.0.102",
    [string]$CertsDir = "certs",
    [string]$Password = "mediastorage"
)

$ErrorActionPreference = "Stop"

$openssl = "openssl"
if (-not (Get-Command $openssl -ErrorAction SilentlyContinue)) {
    $gitOpenssl = "C:\Program Files\Git\usr\bin\openssl.exe"
    if (Test-Path $gitOpenssl) {
        $openssl = $gitOpenssl
    } else {
        throw "OpenSSL executable not found. Please install OpenSSL or Git for Windows."
    }
}

if (-not (Test-Path $CertsDir)) {
    New-Item -ItemType Directory -Path $CertsDir -Force | Out-Null
}

Write-Host "Generating Local Root CA..." -ForegroundColor Cyan
& $openssl req -x509 -new -nodes -newkey rsa:4096 -sha256 -days 3650 `
  -keyout "$CertsDir/ca.key" -out "$CertsDir/ca.crt" `
  -subj "/CN=MediaStorage Local Root CA/O=MediaStorage/OU=SelfHosted"

Write-Host "Generating Server Private Key and CSR for $TargetIp..." -ForegroundColor Cyan
& $openssl req -new -nodes -newkey rsa:2048 `
  -keyout "$CertsDir/server.key" -out "$CertsDir/server.csr" `
  -subj "/CN=$TargetIp/O=MediaStorage/OU=Server"

$extContent = @"
basicConstraints = CA:FALSE
nsCertType = server
keyUsage = critical, digitalSignature, keyEncipherment
extendedKeyUsage = serverAuth
subjectAltName = @alt_names

[alt_names]
IP.1 = $TargetIp
IP.2 = 127.0.0.1
DNS.1 = localhost
"@
[System.IO.File]::WriteAllText("$CertsDir/server.ext", $extContent)

Write-Host "Signing Server Certificate with Local Root CA..." -ForegroundColor Cyan
& $openssl x509 -req -in "$CertsDir/server.csr" -CA "$CertsDir/ca.crt" -CAkey "$CertsDir/ca.key" `
  -CAcreateserial -out "$CertsDir/server.crt" -days 1825 -sha256 -extfile "$CertsDir/server.ext"

Write-Host "Exporting PKCS#12 bundle (server.pfx)..." -ForegroundColor Cyan
& $openssl pkcs12 -export -out "$CertsDir/server.pfx" `
  -inkey "$CertsDir/server.key" -in "$CertsDir/server.crt" -certfile "$CertsDir/ca.crt" `
  -passout "pass:$Password"

Remove-Item "$CertsDir/server.csr", "$CertsDir/server.ext" -ErrorAction SilentlyContinue

Write-Host "Verifying server certificate:" -ForegroundColor Green
& $openssl verify -CAfile "$CertsDir/ca.crt" "$CertsDir/server.crt"
& $openssl x509 -in "$CertsDir/server.crt" -text -noout | Select-String -Pattern "IP Address|DNS"
Write-Host "Done! Certificates generated in $CertsDir/" -ForegroundColor Green
