# Solo se ejecuta dentro del contenedor local de preparación.
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Set-Location /privado

# Una instalación anterior puede tener las claves de la base en .env.
$anteriores = @{}
if (Test-Path /fuente/.env) {
    foreach ($linea in Get-Content /fuente/.env) {
        if ($linea -match '^(POSTGRES_PASSWORD|CLAVE_[A-Z_]+)=(.+)$') {
            $anteriores[$Matches[1]] = $Matches[2]
        }
    }
}
function Obtener-Clave([string] $nombre, [string] $actual) {
    $archivo = "postgres/$nombre"
    if (Test-Path $archivo) { return (Get-Content -Raw $archivo).Trim() }
    $clave = if ($actual) { $actual } else { $anteriores[$nombre] }
    if (!$clave -and (Test-Path /datos/PG_VERSION)) {
        throw "Falta $nombre para un volumen existente. Restaura las claves de esa base."
    }
    if (!$clave) { $clave = [Security.Cryptography.RandomNumberGenerator]::GetHexString(48) }
    if ($nombre -notin 'CLAVE_OPERADOR','CLAVE_CONSULTA') {
        Set-Content $archivo -Value $clave -NoNewline
    }
    return $clave
}

New-Item -ItemType Directory -Path postgres,docker/tls,docker/confianza -Force | Out-Null
$null = Obtener-Clave 'POSTGRES_PASSWORD'

if (!(Test-Path jwt.key)) {
    openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:3072 -out jwt.key -quiet
}
if (!(Test-Path jwt.pub)) { openssl pkey -in jwt.key -pubout -out jwt.pub }
if (!(Test-Path ca.crt)) {
    openssl req -x509 -newkey rsa:3072 -nodes -keyout ca.key -out ca.crt -sha256 -days 3650 `
        -subj '/CN=Posta local' -addext 'basicConstraints=critical,CA:TRUE' `
        -addext 'keyUsage=critical,keyCertSign,cRLSign' 2>/dev/null
}
if (!(Test-Path local.crt)) {
    openssl req -newkey rsa:2048 -nodes -keyout local.key -out /tmp/local.csr -subj '/CN=localhost' 2>/dev/null
    @('subjectAltName=DNS:localhost,IP:127.0.0.1,DNS:seguridad,DNS:admision,DNS:tarifas',
      'basicConstraints=critical,CA:FALSE','keyUsage=critical,digitalSignature,keyEncipherment',
      'extendedKeyUsage=serverAuth') | Set-Content /tmp/local.ext
    openssl x509 -req -in /tmp/local.csr -CA ca.crt -CAkey ca.key -out local.crt -days 365 -sha256 -extfile /tmp/local.ext
}
openssl verify -CAfile ca.crt local.crt
Copy-Item ca.crt,local.crt,local.key -Destination docker/tls -Force
Copy-Item ca.crt -Destination docker/confianza/ca-certificates.crt -Force

foreach ($servicio in 'seguridad','tarifas','admision') {
    $api = "/api/$servicio"
    $docker = "docker/$servicio"
    New-Item -ItemType Directory -Path $docker -Force | Out-Null
    $privado = @("$docker/appsettings.Local.json","$api/appsettings.Local.json") |
        Where-Object { Test-Path $_ } | Select-Object -First 1
    $previo = if ($privado) { Get-Content -Raw $privado | ConvertFrom-Json }
    $claves = @{}
    foreach ($tipo in 'Lectura','Escritura') {
        $variable = if ($tipo -eq 'Lectura') { "CLAVE_LECTURA_$servicio" } else { "CLAVE_$servicio" }
        $cadena = [System.Data.Common.DbConnectionStringBuilder]::new()
        if ($previo) { $cadena.set_ConnectionString($previo.ConnectionStrings.$tipo) }
        $actual = if ($cadena.ContainsKey('Password')) { $cadena['Password'] }
        $claves[$tipo] = Obtener-Clave $variable.ToUpperInvariant() $actual
    }
    $datos = [ordered]@{ ConnectionStrings = [ordered]@{} }
    if ($servicio -eq 'seguridad') {
        foreach ($cuenta in 'Operador','Consulta') {
            $datos[$cuenta] = @{ Clave = Obtener-Clave ("CLAVE_$cuenta".ToUpperInvariant()) $previo.$cuenta.Clave }
        }
    }
    foreach ($perfil in 'Docker','Development') {
        $ruta = if ($perfil -eq 'Docker') { "$docker/appsettings.Local.json" } else { "$api/appsettings.Local.json" }
        if (Test-Path $ruta) { continue }
        $plantilla = Get-Content -Raw "$api/appsettings.$perfil.json" | ConvertFrom-Json
        foreach ($tipo in 'Lectura','Escritura') {
            $cadena.set_ConnectionString($plantilla.ConnectionStrings.$tipo)
            $cadena['Password'] = [string]$claves[$tipo]
            $datos.ConnectionStrings[$tipo] = $cadena.ToString()
        }
        $datos | ConvertTo-Json -Depth 4 | Set-Content $ruta
    }

    # Cada API recibe únicamente sus archivos de ejecución, en modo de solo lectura.
    Copy-Item jwt.pub,local.crt,local.key -Destination $docker -Force
    if ($servicio -eq 'seguridad') { Copy-Item jwt.key -Destination $docker -Force }
    foreach ($clave in Get-ChildItem "$docker/*.key") {
        chgrp 1654 $clave.FullName
        chmod 640 $clave.FullName
    }
}
Write-Host 'Configuracion privada de Docker y Visual Studio lista.'
