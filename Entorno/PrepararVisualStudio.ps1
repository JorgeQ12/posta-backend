# Genera una vez los archivos privados de cada proyecto y conserva sus ediciones.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Preparar.ps1')
Escribir-ConfiguracionPrivada 'DOTNET_Seguridad' 'seguridad' 'Development'
Escribir-ConfiguracionPrivada 'DOTNET_Tarifas_Envios' 'tarifas' 'Development'
Escribir-ConfiguracionPrivada 'DOTNET_Admision_Envios' 'admision' 'Development'
Write-Host 'Visual Studio preparado. Cada .Api tiene su propio appsettings.Local.json.'
