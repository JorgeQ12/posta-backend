# Genera los archivos privados y aprovisiona PostgreSQL desde el equipo del operador.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9.-]+$')][string] $HostPostgres,
    [Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9.-]+\.render\.com$')][string] $HostExterno,
    [Parameter(Mandatory)][ValidatePattern('^https://[a-zA-Z0-9.-]+(:\d+)?$')][string] $OrigenPermitido,
    [Parameter(Mandatory)][ValidatePattern('^https://[a-zA-Z0-9.-]+(:\d+)?/?$')][string] $UrlTarifas,
    [switch] $SoloArchivos
)
$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$destino = Join-Path $raiz '.local/render'
$openssl = (Get-Command openssl -ErrorAction SilentlyContinue | Select-Object -First 1).Source
if (!$openssl) { $openssl = Join-Path $env:ProgramFiles 'Git\usr\bin\openssl.exe' }
if (!(Test-Path -LiteralPath $openssl)) { throw 'Instala OpenSSL o Git para Windows.' }

function Invoke-OpenSslRender {
    & $openssl @args
    if ($LASTEXITCODE -ne 0) { throw 'OpenSSL no pudo completar la operacion.' }
}

$seguridad = Join-Path $destino 'seguridad'
New-Item -ItemType Directory -Path $seguridad -Force | Out-Null
$privada = Join-Path $seguridad 'jwt.key'
$publica = Join-Path $seguridad 'jwt.pub'
if (!(Test-Path -LiteralPath $privada)) {
    Invoke-OpenSslRender genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:3072 -out $privada -quiet
}
Invoke-OpenSslRender pkey -in $privada -pubout -out $publica

$clavesPostgres = @()
foreach ($esquema in 'seguridad','admision','tarifas') {
    $carpeta = Join-Path $destino $esquema
    New-Item -ItemType Directory -Path $carpeta -Force | Out-Null
    if ($esquema -ne 'seguridad') { Copy-Item -LiteralPath $publica -Destination $carpeta -Force }
    $archivo = Join-Path $carpeta 'appsettings.Local.json'
    $anterior = if (Test-Path -LiteralPath $archivo) { Get-Content -Raw -LiteralPath $archivo | ConvertFrom-Json }
    $configuracion = [ordered]@{ OrigenPermitido = $OrigenPermitido; ConnectionStrings = [ordered]@{} }
    foreach ($acceso in 'Escritura','Lectura') {
        $rol = if ($acceso -eq 'Escritura') { "app_$esquema" } else { "lectura_$esquema" }
        $cadena = [System.Data.Common.DbConnectionStringBuilder]::new()
        if ($anterior) { $cadena.set_ConnectionString($anterior.ConnectionStrings.$acceso) }
        $clave = if ($cadena.ContainsKey('Password')) { $cadena['Password'] }
        if (!$clave) { $clave = Invoke-OpenSslRender rand -hex 24 }
        $clavesPostgres += $clave
        $cadena.set_ConnectionString("Host=$HostPostgres;Database=admision_envios;Username=$rol;SSL Mode=Require;GSS Encryption Mode=Disable;Maximum Pool Size=8")
        $cadena['Password'] = "$clave"
        $configuracion.ConnectionStrings[$acceso] = $cadena.ToString()
    }
    if ($esquema -eq 'seguridad') {
        foreach ($cuenta in 'Operador','Consulta') {
            $clave = $anterior.$cuenta.Clave
            if (!$clave) { $clave = Invoke-OpenSslRender rand -hex 18 }
            $configuracion[$cuenta] = @{ Clave = "$clave" }
        }
    }
    if ($esquema -eq 'admision') { $configuracion.Tarifas = @{ Url = $UrlTarifas.TrimEnd('/') + '/' } }
    $configuracion | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $archivo -Encoding UTF8
}
Write-Host 'Archivos privados en .local/render/seguridad, .local/render/admision y .local/render/tarifas.'
if ($SoloArchivos) { return }

# Solo el contenedor temporal de psql recibe la clave administrativa por entrada estandar.
$sql = Join-Path $raiz 'Entorno/Inicializar.sql'
$admin = Read-Host 'Clave de posta_admin para la base en Render' -AsSecureString
$entrada = @([Net.NetworkCredential]::new('', $admin).Password) + $clavesPostgres
$provision = @'
for clave in PGPASSWORD CLAVE_SEGURIDAD CLAVE_LECTURA_SEGURIDAD CLAVE_ADMISION CLAVE_LECTURA_ADMISION CLAVE_TARIFAS CLAVE_LECTURA_TARIFAS; do
    IFS= read -r valor
    export "$clave=$valor"
done
exec psql -X -w -v render=1 -f /inicializar.sql
'@
try {
    $entrada | docker run --rm -i -v "${sql}:/inicializar.sql:ro" -e "PGHOST=$HostExterno" -e PGUSER=posta_admin -e PGDATABASE=admision_envios `
        -e PGSSLMODE=verify-full -e PGSSLROOTCERT=/etc/ssl/certs/ca-certificates.crt postgres:17-alpine `
        sh -ec ("tr -d '\r' | sh -ec '" + $provision.Replace("`r","") + "'")
    if ($LASTEXITCODE -ne 0) { throw 'Revisa el acceso de tu IP a Render Postgres y los permisos de posta_admin.' }
} finally {
    $entrada = $null
    $admin.Dispose()
}
Write-Host 'PostgreSQL inicializado. Retira el acceso externo y sube los archivos de cada servicio en Secret Files.'
