# Comprobaciones de estructura sin iniciar las API ni la base de datos.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$fallos = [System.Collections.Generic.List[string]]::new()

function Confirmar-ArchivoCapa([string] $ruta) {
    if (!(Test-Path -LiteralPath $ruta -PathType Leaf)) {
        $fallos.Add("Falta $ruta")
    }
}

function Confirmar-RaizAdaptador([string] $ruta) {
    Confirmar-ArchivoCapa "$ruta/RegistroDependencias.cs"
    foreach ($archivo in Get-ChildItem -LiteralPath $ruta -File -Filter '*.cs' -ErrorAction SilentlyContinue) {
        if ($archivo.Name -ne 'RegistroDependencias.cs') {
            $fallos.Add("Ubica $($archivo.FullName) en la carpeta de su responsabilidad.")
        }
    }
}

foreach ($servicio in Get-ChildItem -LiteralPath $raiz -Directory -Filter 'DOTNET_*_MS') {
    $prefijo = Join-Path $servicio.FullName ($servicio.Name -replace '_MS$','')
    $aplicacion = "$prefijo.Aplicacion"
    $dominio = "$prefijo.Dominio"
    $api = "$prefijo.Api"
    $operaciones = 0
    Confirmar-ArchivoCapa "$aplicacion/RegistroDependencias.cs"
    foreach ($tipo in 'Configuracion/DocumentacionApi','Errores/ManejadorExcepciones','Errores/ManejoErrores',
            'Respuestas/ExtensionesResultado','Seguridad/SeguridadApi') {
        Confirmar-ArchivoCapa "$api/$tipo.cs"
    }

    $persistencia = "$prefijo.Persistencia"
    Confirmar-RaizAdaptador $persistencia
    foreach ($tipo in 'Contextos/ContextoBase','Contextos/ContextoLectura','Contextos/ContextoEscritura',
            'Repositorios/RepositorioLectura','Repositorios/RepositorioEscritura','Opciones/OpcionesConexion',
            'Inicializacion/InicializadorBaseDatos','Inicializacion/DatosIniciales') {
        Confirmar-ArchivoCapa "$persistencia/$tipo.cs"
    }
    if (!(Get-ChildItem -LiteralPath "$persistencia/Mapeos" -File -Filter 'Mapeo*.cs' -ErrorAction SilentlyContinue)) {
        $fallos.Add("Faltan mapeos de EF en $persistencia/Mapeos.")
    }
    if (Test-Path -LiteralPath "$prefijo.Integracion") {
        Confirmar-RaizAdaptador "$prefijo.Integracion"
        foreach ($tipo in 'Tarifas/ClienteTarifas','Tarifas/OpcionesTarifas','Http/ManejadorTokenOperador') {
            Confirmar-ArchivoCapa "$prefijo.Integracion/$tipo.cs"
        }
    }
    if (Test-Path -LiteralPath "$prefijo.Autenticacion") {
        Confirmar-RaizAdaptador "$prefijo.Autenticacion"
        foreach ($tipo in 'Claves/ServicioClaves','Tokens/EmisorToken','Opciones/OpcionesJwt') {
            Confirmar-ArchivoCapa "$prefijo.Autenticacion/$tipo.cs"
        }
    }

    foreach ($contrato in 'IRepositorioLectura','IRepositorioEscritura','IUnidadDeTrabajo') {
        Confirmar-ArchivoCapa "$dominio/Comunes/Contratos/$contrato.cs"
        foreach ($copia in Get-ChildItem -LiteralPath "$aplicacion/Modulos" -Recurse -File -Filter "$contrato.cs") {
            $fallos.Add("El contrato generico $($copia.FullName) pertenece a Dominio.")
        }
    }

    foreach ($archivo in Get-ChildItem -LiteralPath "$aplicacion/Modulos" -Recurse -File -Filter '*.cs') {
        $partes = $archivo.FullName.Substring($aplicacion.Length + 1).Split([char[]]'\/')
        if ($partes.Count -ne 7 -or $partes[2] -ne 'CasosDeUso' -or $partes[4] -notin 'Comandos','Consultas') { continue }

        $modulo, $funcion, $grupo, $nombre = $partes[1,3,4,5]
        $tipo = if ($grupo -eq 'Comandos') { 'Comando' } else { 'Consulta' }
        if ($archivo.BaseName -notin "$nombre$tipo","$($nombre)Manejador","$($nombre)Respuesta","$($nombre)Validador") {
            $fallos.Add("Revisa el alcance de $($archivo.FullName).")
        }
        if ($archivo.BaseName -ne "$($nombre)Manejador") { continue }

        $operaciones++
        Confirmar-ArchivoCapa "$($archivo.DirectoryName)/$nombre$tipo.cs"
        Confirmar-ArchivoCapa "$($archivo.DirectoryName)/$($nombre)Respuesta.cs"
        if ((Get-Content -Raw -LiteralPath $archivo.FullName) -notmatch 'Resultado\s*<') {
            $fallos.Add("Falta Resultado<T> en $($archivo.FullName).")
        }
    }

    $publicadas = 0
    foreach ($endpoint in Get-ChildItem -LiteralPath "$api/Endpoints" -Recurse -File -Filter '*Endpoint.cs') {
        $publicadas++
        $partes = $endpoint.FullName.Substring($api.Length + 1).Split([char[]]'\/')
        $modulo, $funcion, $grupo = $partes[1,2,3]
        $nombre = $endpoint.BaseName -replace 'Endpoint$',''
        $tipo = if ($grupo -eq 'Comandos') { 'Comando' } else { 'Consulta' }
        $carpeta = "$aplicacion/Modulos/$modulo/CasosDeUso/$funcion/$grupo/$nombre"
        Confirmar-ArchivoCapa "$carpeta/$nombre$tipo.cs"
        Confirmar-ArchivoCapa "$carpeta/$($nombre)Manejador.cs"
        $codigo = Get-Content -Raw -LiteralPath $endpoint.FullName
        if ($codigo -notmatch '\bManejar\s*\([^)]*\)\s*=>' -or $codigo -match '\b(Map(Get|Post|Delete|Put|Patch)|Mapear|catch)\s*\(') {
            $fallos.Add("Revisa la adaptacion HTTP en $($endpoint.FullName).")
        }
    }
    if (!$publicadas -or !$operaciones) { $fallos.Add("No se detectaron operaciones en $prefijo.") }
    Write-Host "$($servicio.Name) - $operaciones casos de uso y $publicadas operaciones HTTP."
}
if ($fallos.Count) { throw ($fallos -join [Environment]::NewLine) }
Write-Host 'Contratos, adaptadores, operaciones y endpoints verificados.'
