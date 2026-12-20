[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$carpeta = Join-Path $raiz '.local\render'
$openssl = (Get-Command openssl -ErrorAction SilentlyContinue | Select-Object -First 1).Source
if (!$openssl) { $openssl = Join-Path $env:ProgramFiles 'Git\usr\bin\openssl.exe' }
if (!(Test-Path -LiteralPath $openssl)) { throw 'Instala OpenSSL o Git para Windows.' }
New-Item -ItemType Directory -Force -Path $carpeta | Out-Null
$privada = Join-Path $carpeta 'jwt.key'
$publica = Join-Path $carpeta 'jwt.pub'
if (!(Test-Path -LiteralPath $privada)) {
    & $openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:3072 -out $privada -quiet
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo crear la clave privada.' }
}
& $openssl pkey -in $privada -pubout -out $publica
if ($LASTEXITCODE -ne 0) { throw 'No se pudo exportar la clave publica.' }
[IO.File]::WriteAllText((Join-Path $carpeta 'JWT_PRIVADA_B64.txt'), [Convert]::ToBase64String([IO.File]::ReadAllBytes($privada)))
[IO.File]::WriteAllText((Join-Path $carpeta 'JWT_PUBLICA_B64.txt'), [Convert]::ToBase64String([IO.File]::ReadAllBytes($publica)))
Write-Host 'Las claves de Render estan en .local\render. Manten los cuatro archivos fuera de Git.'
