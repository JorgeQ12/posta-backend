# Solo para desarrollo local. Los secretos quedan fuera del control de versiones.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$destino = Join-Path $raiz '.local'
$entorno = Join-Path $raiz '.env'
$openssl = (Get-Command openssl -ErrorAction SilentlyContinue | Select-Object -First 1).Source
if (!$openssl) { $openssl = Join-Path $env:ProgramFiles 'Git\usr\bin\openssl.exe' }
if (!(Test-Path -LiteralPath $openssl)) { throw 'Se necesita OpenSSL. Puedes usar el incluido con Git para Windows.' }

function Invoke-OpenSslLocal {
    & $openssl @args
    if ($LASTEXITCODE -ne 0) { throw 'OpenSSL no completo la operacion.' }
}

New-Item -ItemType Directory -Force -Path $destino | Out-Null
$variables = @(
    'POSTGRES_PASSWORD', 'CLAVE_SEGURIDAD', 'CLAVE_ADMISION', 'CLAVE_TARIFAS', 'CLAVE_OPERADOR', 'CLAVE_CONSULTA',
    'CLAVE_LECTURA_SEGURIDAD', 'CLAVE_LECTURA_ADMISION', 'CLAVE_LECTURA_TARIFAS'
)
$contenido = if (Test-Path -LiteralPath $entorno) { [IO.File]::ReadAllText($entorno) } else { '' }
$nuevas = foreach ($nombre in $variables) {
    if ($contenido -notmatch "(?m)^\s*$nombre\s*=") {
        "$nombre=$(Invoke-OpenSslLocal rand -hex 18)"
    }
}
if ($nuevas) {
    $salto = [Environment]::NewLine
    $prefijo = if ($contenido -and !$contenido.EndsWith("`n")) { $salto } else { '' }
    [IO.File]::AppendAllText($entorno, $prefijo + ($nuevas -join $salto) + $salto)
}
Push-Location $destino
try {
    if (!(Test-Path -LiteralPath 'jwt.key')) {
        Invoke-OpenSslLocal genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:3072 -out jwt.key -quiet
    }
    Invoke-OpenSslLocal pkey -in jwt.key -pubout -out jwt.pub
    if (!(Test-Path -LiteralPath 'ca.crt')) {
        Invoke-OpenSslLocal req -x509 -newkey rsa:3072 -nodes -keyout ca.key -out ca.crt -sha256 -days 365 -subj '/CN=Envios Desarrollo Local' -addext 'basicConstraints=critical,CA:TRUE' -addext 'keyUsage=critical,keyCertSign,cRLSign'
    }
    if (!(Test-Path -LiteralPath 'local.crt')) {
        Invoke-OpenSslLocal req -newkey rsa:2048 -nodes -keyout local.key -out local.csr -subj '/CN=localhost'
        @('subjectAltName=DNS:localhost,IP:127.0.0.1,DNS:seguridad,DNS:admision,DNS:tarifas',
          'basicConstraints=critical,CA:FALSE','keyUsage=critical,digitalSignature,keyEncipherment',
          'extendedKeyUsage=serverAuth') | Set-Content -LiteralPath local.ext -Encoding Ascii
        Invoke-OpenSslLocal x509 -req -in local.csr -CA ca.crt -CAkey ca.key -CAcreateserial -out local.crt -days 180 -sha256 -extfile local.ext
    }
    Invoke-OpenSslLocal verify -CAfile ca.crt local.crt
} finally { Pop-Location }
Write-Host 'Credenciales locales de operador y consulta preparadas en .env.'
