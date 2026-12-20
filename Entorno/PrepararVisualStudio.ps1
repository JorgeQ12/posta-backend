# Preparación local para ejecutar con el perfil de cada API en Visual Studio.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
& (Join-Path $PSScriptRoot 'Preparar.ps1')

# Las claves locales de Preparar.ps1 son hexadecimales y se leen sin ejecutarlas.
$claves = @{}
foreach ($linea in Get-Content -LiteralPath (Join-Path $raiz '.env') -Encoding UTF8) {
    if ($linea -match '^(CLAVE_[A-Z_]+)=(.+)$') {
        $claves[$Matches[1]] = $Matches[2]
    }
}

function Obtener-ClaveLocal([string] $nombre) {
    if ([string]::IsNullOrWhiteSpace($claves[$nombre])) {
        throw "Falta $nombre en .env."
    }
    return $claves[$nombre]
}

function Configurar-SecretosApi([string] $proyecto, [string] $esquema) {
    $carpeta = Join-Path $raiz "$($proyecto)_MS/$proyecto.Api"
    $ruta = Join-Path $carpeta 'appsettings.Development.json'
    $configuracion = Get-Content -LiteralPath $ruta -Raw -Encoding UTF8 | ConvertFrom-Json
    $secretos = @{}
    foreach ($acceso in 'Lectura', 'Escritura') {
        $nombre = if ($acceso -eq 'Lectura') { "CLAVE_LECTURA_$esquema" } else { "CLAVE_$esquema" }
        $conexion = [System.Data.Common.DbConnectionStringBuilder]::new()
        $conexion.set_ConnectionString($configuracion.ConnectionStrings.$acceso)
        $conexion['Password'] = Obtener-ClaveLocal $nombre
        $secretos["ConnectionStrings:$acceso"] = $conexion.ToString()
    }
    if ($esquema -eq 'SEGURIDAD') {
        $secretos['Operador:Clave'] = Obtener-ClaveLocal 'CLAVE_OPERADOR'
        $secretos['Consulta:Clave'] = Obtener-ClaveLocal 'CLAVE_CONSULTA'
    }

    # El contenido se entrega por entrada estándar para mantenerlo fuera de los argumentos.
    $secretos | ConvertTo-Json -Compress | dotnet user-secrets set --project (Join-Path $carpeta "$proyecto.Api.csproj")
    if ($LASTEXITCODE -ne 0) { throw "No se pudieron configurar los secretos de $proyecto.Api." }
    Write-Host "$proyecto.Api configurada para desarrollo local."
}

$OutputEncoding = [System.Text.UTF8Encoding]::new($false)
Configurar-SecretosApi 'DOTNET_Seguridad' 'SEGURIDAD'
Configurar-SecretosApi 'DOTNET_Tarifas_Envios' 'TARIFAS'
Configurar-SecretosApi 'DOTNET_Admision_Envios' 'ADMISION'
