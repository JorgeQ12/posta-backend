# posta-backend

[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/) [![Arquitectura hexagonal](https://img.shields.io/badge/Arquitectura-Hexagonal-166534)](#arquitectura) [![PostgreSQL 17](https://img.shields.io/badge/PostgreSQL-17-336791)](https://www.postgresql.org/)

[Inicio rápido](#inicio) · [Configuración](#configuracion) · [API y ejemplos](#api) · [Pruebas](#pruebas) · [Render](#despliegue) · [Dependencias](#dependencias) · [Diagnóstico](#diagnostico)

## 📝 Descripción

Posta permite cotizar paquetes, registrar ventas y recuperar la guía y los datos de facturación de cada envío. Tres microservicios de .NET 10 separan la sesión, las tarifas y la admisión. El [cliente Angular](https://github.com/JorgeQ12/Angular_Admision_Envios) utiliza los importes y direcciones que quedaron registrados en cada venta para imprimir sus documentos.

<a id="arquitectura"></a>
## 🏗️ Arquitectura del sistema

| Servicio | Responsabilidad | Solución | Contrato |
|---|---|---|---|
| Seguridad | Autentica al usuario, emite la cookie y permite consultar y cerrar la sesión. | [DOTNET_Seguridad_MS](DOTNET_Seguridad_MS/DOTNET_Seguridad_MS.slnx) | [YAML](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/wwwroot/openapi.yaml) |
| Tarifas | Lee la configuración vigente, valida el paquete y liquida el cobro. | [DOTNET_Tarifas_Envios_MS](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios_MS.slnx) | [YAML](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/wwwroot/openapi.yaml) |
| Admisión | Consulta ciudades, valida el importe con Tarifas, registra la guía y entrega el reporte. | [DOTNET_Admision_Envios_MS](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios_MS.slnx) | [YAML](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/wwwroot/openapi.yaml) |

### 🔷 Diagrama de componentes y flujo

```mermaid
graph TD
    U["Angular o cURL"] -->|HTTPS| W["Nginx local o proxy del frontend"]
    W -->|Sesión| S["Seguridad"]
    W -->|Tarifa y cotización| T["Tarifas"]
    W -->|Ciudades, envíos y ventas| A["Admisión"]
    A -->|HTTPS · cotización con Bearer| T
    subgraph PG["PostgreSQL 17 · admision_envios"]
        DS[("seguridad")]
        DT[("tarifas")]
        DA[("admision")]
    end
    S --> DS
    T --> DT
    A --> DA
```

Cada solución organiza el código por capas y funcionalidad. `.Api` adapta las peticiones HTTP mediante Carter. `.Aplicacion` separa comandos y consultas con MediatR y valida entradas con FluentValidation. `.Dominio` contiene los modelos, las reglas y los contratos. `.Persistencia` implementa repositorios de lectura y escritura con EF Core y Ardalis.Specification y coordina los cambios con la unidad de trabajo. Seguridad añade `.Autenticacion` para las claves y los JWT. Admisión añade `.Integracion` para el cliente HTTP de Tarifas.

1. Seguridad autentica al operador y devuelve sus permisos. El navegador conserva el JWT en la cookie `__Host-sesion`.
2. Tarifas calcula el flete, el recargo y el IVA. Cotizar no consume un número de guía.
3. Al confirmar, Admisión vuelve a consultar el precio **antes** de abrir la transacción. Si coincide con `totalAceptado`, registra el historial de las personas, el consecutivo, la guía y el cobro en una transacción serializable.
4. Las reimpresiones usan el historial guardado. Un cambio posterior de dirección o tarifa conserva la información de las ventas ya registradas.

### 📁 Estructura de directorios

<details>
<summary>Ver el árbol completo de carpetas y archivos versionados</summary>

```text
posta-backend/
├── DOTNET_Admision_Envios_MS/
│   ├── DOTNET_Admision_Envios.Api/
│   │   ├── Configuracion/
│   │   │   └── DocumentacionApi.cs
│   │   ├── Endpoints/
│   │   │   └── Admision/
│   │   │       ├── Ciudades/
│   │   │       │   ├── Consultas/
│   │   │       │   │   └── ConsultarCiudadesEndpoint.cs
│   │   │       │   └── CiudadEndpoints.cs
│   │   │       ├── Envios/
│   │   │       │   ├── Comandos/
│   │   │       │   │   ├── RegistrarEnvioEndpoint.cs
│   │   │       │   │   └── RegistrarEnvioSolicitud.cs
│   │   │       │   ├── Consultas/
│   │   │       │   │   └── ConsultarEnvioEndpoint.cs
│   │   │       │   └── EnvioEndpoints.cs
│   │   │       └── Reportes/
│   │   │           ├── Consultas/
│   │   │           │   └── ConsultarVentasEndpoint.cs
│   │   │           └── ReporteEndpoints.cs
│   │   ├── Errores/
│   │   │   ├── ManejadorExcepciones.cs
│   │   │   └── ManejoErrores.cs
│   │   ├── Properties/
│   │   │   └── launchSettings.json
│   │   ├── Respuestas/
│   │   │   └── ExtensionesResultado.cs
│   │   ├── Seguridad/
│   │   │   ├── Permisos.cs
│   │   │   └── SeguridadApi.cs
│   │   ├── wwwroot/
│   │   │   └── openapi.yaml
│   │   ├── appsettings.Development.json
│   │   ├── appsettings.Docker.json
│   │   ├── appsettings.json
│   │   ├── appsettings.Production.json
│   │   ├── DOTNET_Admision_Envios.Api.csproj
│   │   └── Program.cs
│   ├── DOTNET_Admision_Envios.Aplicacion/
│   │   ├── Comunes/
│   │   │   ├── Comportamientos/
│   │   │   │   └── ComportamientoValidacion.cs
│   │   │   └── Modelos/
│   │   │       ├── Excepciones/
│   │   │       │   └── ConflictoDeEscrituraException.cs
│   │   │       ├── Error.cs
│   │   │       ├── IResultado.cs
│   │   │       ├── Resultado.cs
│   │   │       └── TipoError.cs
│   │   ├── Modulos/
│   │   │   └── Admision/
│   │   │       ├── CasosDeUso/
│   │   │       │   ├── Ciudades/
│   │   │       │   │   └── Consultas/
│   │   │       │   │       └── ConsultarCiudades/
│   │   │       │   │           ├── ConsultarCiudadesConsulta.cs
│   │   │       │   │           ├── ConsultarCiudadesManejador.cs
│   │   │       │   │           └── ConsultarCiudadesRespuesta.cs
│   │   │       │   ├── Envios/
│   │   │       │   │   ├── Comandos/
│   │   │       │   │   │   └── RegistrarEnvio/
│   │   │       │   │   │       ├── Dtos/
│   │   │       │   │   │       │   ├── Cotizacion.cs
│   │   │       │   │   │       │   └── Persona.cs
│   │   │       │   │   │       ├── Errores/
│   │   │       │   │   │       │   ├── ErroresDeCotizacion.cs
│   │   │       │   │   │       │   └── ErroresRegistroEnvio.cs
│   │   │       │   │   │       ├── RegistrarEnvioComando.cs
│   │   │       │   │   │       ├── RegistrarEnvioManejador.cs
│   │   │       │   │   │       ├── RegistrarEnvioRespuesta.cs
│   │   │       │   │   │       └── RegistrarEnvioValidador.cs
│   │   │       │   │   ├── Comunes/
│   │   │       │   │   │   └── Dtos/
│   │   │       │   │   │       ├── CobroRespuesta.cs
│   │   │       │   │   │       ├── DatosPaquete.cs
│   │   │       │   │   │       └── PersonaRegistrada.cs
│   │   │       │   │   └── Consultas/
│   │   │       │   │       └── ConsultarEnvio/
│   │   │       │   │           ├── Errores/
│   │   │       │   │           │   └── ErroresConsultaEnvio.cs
│   │   │       │   │           ├── ConsultarEnvioConsulta.cs
│   │   │       │   │           ├── ConsultarEnvioManejador.cs
│   │   │       │   │           ├── ConsultarEnvioRespuesta.cs
│   │   │       │   │           └── ConsultarEnvioValidador.cs
│   │   │       │   └── Reportes/
│   │   │       │       └── Consultas/
│   │   │       │           └── ConsultarVentas/
│   │   │       │               ├── Dtos/
│   │   │       │               │   ├── Ubicacion.cs
│   │   │       │               │   └── Venta.cs
│   │   │       │               ├── ConsultarVentasConsulta.cs
│   │   │       │               ├── ConsultarVentasManejador.cs
│   │   │       │               ├── ConsultarVentasRespuesta.cs
│   │   │       │               └── ConsultarVentasValidador.cs
│   │   │       ├── Contratos/
│   │   │       │   └── IServicioTarifas.cs
│   │   │       └── Especificaciones/
│   │   │           ├── Ciudades/
│   │   │           │   ├── CiudadesPorNombre.cs
│   │   │           │   ├── CiudadPorCodigo.cs
│   │   │           │   └── CodigosDeCiudad.cs
│   │   │           ├── Clientes/
│   │   │           │   ├── ClientePorDocumento.cs
│   │   │           │   └── HistorialPorDatos.cs
│   │   │           ├── Envios/
│   │   │           │   ├── ConsecutivoDeGuia.cs
│   │   │           │   └── EnvioPorNumero.cs
│   │   │           └── Reportes/
│   │   │               └── VentasPorPagina.cs
│   │   ├── DOTNET_Admision_Envios.Aplicacion.csproj
│   │   └── RegistroDependencias.cs
│   ├── DOTNET_Admision_Envios.Dominio/
│   │   ├── Comunes/
│   │   │   └── Contratos/
│   │   │       ├── IRepositorioEscritura.cs
│   │   │       ├── IRepositorioLectura.cs
│   │   │       └── IUnidadDeTrabajo.cs
│   │   ├── Modulos/
│   │   │   └── Admision/
│   │   │       ├── Modelos/
│   │   │       │   ├── Clientes/
│   │   │       │   │   ├── Ciudad.cs
│   │   │       │   │   ├── Cliente.cs
│   │   │       │   │   └── HistorialCliente.cs
│   │   │       │   └── Envios/
│   │   │       │       ├── Consecutivo.cs
│   │   │       │       └── Envio.cs
│   │   │       ├── ObjetosDeValor/
│   │   │       │   └── Envios/
│   │   │       │       ├── DetalleCobro.cs
│   │   │       │       ├── NumeroGuia.cs
│   │   │       │       └── Paquete.cs
│   │   │       └── Validaciones/
│   │   │           └── DatosDeContacto.cs
│   │   └── DOTNET_Admision_Envios.Dominio.csproj
│   ├── DOTNET_Admision_Envios.Integracion/
│   │   ├── Http/
│   │   │   └── ManejadorTokenOperador.cs
│   │   ├── Tarifas/
│   │   │   ├── ClienteTarifas.cs
│   │   │   └── OpcionesTarifas.cs
│   │   ├── DOTNET_Admision_Envios.Integracion.csproj
│   │   └── RegistroDependencias.cs
│   ├── DOTNET_Admision_Envios.Persistencia/
│   │   ├── Contextos/
│   │   │   ├── ContextoBase.cs
│   │   │   ├── ContextoEscritura.cs
│   │   │   ├── ContextoLectura.cs
│   │   │   └── FabricaContextoEscritura.cs
│   │   ├── Inicializacion/
│   │   │   ├── DatosIniciales.cs
│   │   │   └── InicializadorBaseDatos.cs
│   │   ├── Mapeos/
│   │   │   ├── MapeoCiudad.cs
│   │   │   ├── MapeoCliente.cs
│   │   │   ├── MapeoConsecutivo.cs
│   │   │   ├── MapeoEnvio.cs
│   │   │   └── MapeoHistorialCliente.cs
│   │   ├── Migraciones/
│   │   │   ├── 20261220203340_InicialAdmision.cs
│   │   │   ├── 20261220203340_InicialAdmision.Designer.cs
│   │   │   └── ContextoEscrituraModelSnapshot.cs
│   │   ├── Opciones/
│   │   │   └── OpcionesConexion.cs
│   │   ├── Repositorios/
│   │   │   ├── RepositorioEscritura.cs
│   │   │   └── RepositorioLectura.cs
│   │   ├── Transacciones/
│   │   │   └── UnidadDeTrabajo.cs
│   │   ├── DOTNET_Admision_Envios.Persistencia.csproj
│   │   └── RegistroDependencias.cs
│   ├── Pruebas/
│   │   ├── DOTNET_Admision_Envios.Pruebas.Integracion/
│   │   │   ├── Api/
│   │   │   │   ├── PermisosHttpPruebas.cs
│   │   │   │   ├── RegistrarEnvioHttpPruebas.cs
│   │   │   │   └── ServidorAdmision.cs
│   │   │   ├── Persistencia/
│   │   │   │   ├── ModeloPostgresPruebas.cs
│   │   │   │   └── SeparacionRepositoriosPruebas.cs
│   │   │   ├── Tarifas/
│   │   │   │   └── ClienteTarifasPruebas.cs
│   │   │   └── DOTNET_Admision_Envios.Pruebas.Integracion.csproj
│   │   └── DOTNET_Admision_Envios.Pruebas.Unitarias/
│   │       ├── Admision/
│   │       │   └── RegistrarEnvioPruebas.cs
│   │       └── DOTNET_Admision_Envios.Pruebas.Unitarias.csproj
│   ├── .dockerignore
│   ├── Dockerfile
│   └── DOTNET_Admision_Envios_MS.slnx
├── DOTNET_Seguridad_MS/
│   ├── DOTNET_Seguridad.Api/
│   │   ├── Configuracion/
│   │   │   └── DocumentacionApi.cs
│   │   ├── Endpoints/
│   │   │   └── Seguridad/
│   │   │       └── Sesion/
│   │   │           ├── Comandos/
│   │   │           │   ├── CerrarSesionEndpoint.cs
│   │   │           │   └── IniciarSesionEndpoint.cs
│   │   │           ├── Consultas/
│   │   │           │   └── ConsultarSesionEndpoint.cs
│   │   │           └── SesionEndpoints.cs
│   │   ├── Errores/
│   │   │   ├── ManejadorExcepciones.cs
│   │   │   └── ManejoErrores.cs
│   │   ├── Properties/
│   │   │   └── launchSettings.json
│   │   ├── Respuestas/
│   │   │   └── ExtensionesResultado.cs
│   │   ├── Seguridad/
│   │   │   ├── SeguridadApi.cs
│   │   │   └── SesionNavegador.cs
│   │   ├── wwwroot/
│   │   │   └── openapi.yaml
│   │   ├── appsettings.Development.json
│   │   ├── appsettings.Docker.json
│   │   ├── appsettings.json
│   │   ├── appsettings.Production.json
│   │   ├── DOTNET_Seguridad.Api.csproj
│   │   └── Program.cs
│   ├── DOTNET_Seguridad.Aplicacion/
│   │   ├── Comunes/
│   │   │   ├── Comportamientos/
│   │   │   │   └── ComportamientoValidacion.cs
│   │   │   └── Modelos/
│   │   │       ├── Error.cs
│   │   │       ├── IResultado.cs
│   │   │       ├── Resultado.cs
│   │   │       └── TipoError.cs
│   │   ├── Modulos/
│   │   │   └── Seguridad/
│   │   │       ├── CasosDeUso/
│   │   │       │   └── Sesion/
│   │   │       │       ├── Comandos/
│   │   │       │       │   ├── CerrarSesion/
│   │   │       │       │   │   ├── CerrarSesionComando.cs
│   │   │       │       │   │   ├── CerrarSesionManejador.cs
│   │   │       │       │   │   └── CerrarSesionRespuesta.cs
│   │   │       │       │   └── IniciarSesion/
│   │   │       │       │       ├── Dtos/
│   │   │       │       │       │   ├── CredencialUsuarioDto.cs
│   │   │       │       │       │   └── TokenSesionDto.cs
│   │   │       │       │       ├── Errores/
│   │   │       │       │       │   └── ErroresInicioSesion.cs
│   │   │       │       │       ├── IniciarSesionComando.cs
│   │   │       │       │       ├── IniciarSesionManejador.cs
│   │   │       │       │       ├── IniciarSesionRespuesta.cs
│   │   │       │       │       └── IniciarSesionValidador.cs
│   │   │       │       └── Consultas/
│   │   │       │           └── ConsultarSesion/
│   │   │       │               ├── Dtos/
│   │   │       │               │   └── SesionActualDto.cs
│   │   │       │               ├── Errores/
│   │   │       │               │   └── ErroresConsultaSesion.cs
│   │   │       │               ├── ConsultarSesionConsulta.cs
│   │   │       │               ├── ConsultarSesionManejador.cs
│   │   │       │               └── ConsultarSesionRespuesta.cs
│   │   │       ├── Contratos/
│   │   │       │   ├── IEmisorToken.cs
│   │   │       │   ├── IServicioClaves.cs
│   │   │       │   └── ISesionActual.cs
│   │   │       └── Especificaciones/
│   │   │           └── Sesion/
│   │   │               ├── CredencialPorNombreEspecificacion.cs
│   │   │               └── UsuarioPorNombreEspecificacion.cs
│   │   ├── DOTNET_Seguridad.Aplicacion.csproj
│   │   └── RegistroDependencias.cs
│   ├── DOTNET_Seguridad.Autenticacion/
│   │   ├── Claves/
│   │   │   └── ServicioClaves.cs
│   │   ├── Opciones/
│   │   │   └── OpcionesJwt.cs
│   │   ├── Tokens/
│   │   │   └── EmisorToken.cs
│   │   ├── DOTNET_Seguridad.Autenticacion.csproj
│   │   └── RegistroDependencias.cs
│   ├── DOTNET_Seguridad.Dominio/
│   │   ├── Comunes/
│   │   │   └── Contratos/
│   │   │       ├── IRepositorioEscritura.cs
│   │   │       ├── IRepositorioLectura.cs
│   │   │       └── IUnidadDeTrabajo.cs
│   │   ├── Modulos/
│   │   │   └── Seguridad/
│   │   │       ├── Autorizacion/
│   │   │       │   └── Permisos.cs
│   │   │       ├── Enumeraciones/
│   │   │       │   └── RolUsuario.cs
│   │   │       └── Modelos/
│   │   │           └── Usuario.cs
│   │   └── DOTNET_Seguridad.Dominio.csproj
│   ├── DOTNET_Seguridad.Persistencia/
│   │   ├── Contextos/
│   │   │   ├── ContextoBase.cs
│   │   │   ├── ContextoEscritura.cs
│   │   │   └── ContextoLectura.cs
│   │   ├── Inicializacion/
│   │   │   ├── DatosIniciales.cs
│   │   │   └── InicializadorBaseDatos.cs
│   │   ├── Mapeos/
│   │   │   └── MapeoUsuario.cs
│   │   ├── Migraciones/
│   │   │   ├── 20261220203227_CrearUsuarios.cs
│   │   │   ├── 20261220203227_CrearUsuarios.Designer.cs
│   │   │   ├── 20261220223130_AgregarRolUsuario.cs
│   │   │   ├── 20261220223130_AgregarRolUsuario.Designer.cs
│   │   │   └── ContextoEscrituraModelSnapshot.cs
│   │   ├── Opciones/
│   │   │   ├── OpcionesConexion.cs
│   │   │   └── OpcionesCuenta.cs
│   │   ├── Repositorios/
│   │   │   ├── RepositorioEscritura.cs
│   │   │   └── RepositorioLectura.cs
│   │   ├── DOTNET_Seguridad.Persistencia.csproj
│   │   └── RegistroDependencias.cs
│   ├── Pruebas/
│   │   ├── DOTNET_Seguridad.Pruebas.Integracion/
│   │   │   ├── ApiSeguridad.cs
│   │   │   ├── DOTNET_Seguridad.Pruebas.Integracion.csproj
│   │   │   ├── PersistenciaPruebas.cs
│   │   │   └── SesionPruebas.cs
│   │   └── DOTNET_Seguridad.Pruebas.Unitarias/
│   │       ├── DOTNET_Seguridad.Pruebas.Unitarias.csproj
│   │       └── ValidacionesDeAcceso.cs
│   ├── .dockerignore
│   ├── Dockerfile
│   └── DOTNET_Seguridad_MS.slnx
├── DOTNET_Tarifas_Envios_MS/
│   ├── DOTNET_Tarifas_Envios.Api/
│   │   ├── Configuracion/
│   │   │   └── DocumentacionApi.cs
│   │   ├── Endpoints/
│   │   │   └── Tarifas/
│   │   │       ├── Envios/
│   │   │       │   ├── Consultas/
│   │   │       │   │   └── CotizarEnvioEndpoint.cs
│   │   │       │   └── EnvioEndpoints.cs
│   │   │       └── Tarifas/
│   │   │           ├── Consultas/
│   │   │           │   └── ConsultarTarifaVigenteEndpoint.cs
│   │   │           └── TarifaEndpoints.cs
│   │   ├── Errores/
│   │   │   ├── ManejadorExcepciones.cs
│   │   │   └── ManejoErrores.cs
│   │   ├── Properties/
│   │   │   └── launchSettings.json
│   │   ├── Respuestas/
│   │   │   └── ExtensionesResultado.cs
│   │   ├── Seguridad/
│   │   │   ├── OpcionesJwt.cs
│   │   │   ├── Permisos.cs
│   │   │   └── SeguridadApi.cs
│   │   ├── wwwroot/
│   │   │   └── openapi.yaml
│   │   ├── appsettings.Development.json
│   │   ├── appsettings.Docker.json
│   │   ├── appsettings.json
│   │   ├── appsettings.Production.json
│   │   ├── DOTNET_Tarifas_Envios.Api.csproj
│   │   └── Program.cs
│   ├── DOTNET_Tarifas_Envios.Aplicacion/
│   │   ├── Comunes/
│   │   │   ├── Comportamientos/
│   │   │   │   └── ComportamientoValidacion.cs
│   │   │   └── Modelos/
│   │   │       ├── Error.cs
│   │   │       ├── IResultado.cs
│   │   │       ├── Resultado.cs
│   │   │       └── TipoError.cs
│   │   ├── Modulos/
│   │   │   └── Tarifas/
│   │   │       ├── CasosDeUso/
│   │   │       │   ├── Envios/
│   │   │       │   │   └── Consultas/
│   │   │       │   │       └── CotizarEnvio/
│   │   │       │   │           ├── Errores/
│   │   │       │   │           │   └── CotizarEnvioErrores.cs
│   │   │       │   │           ├── CotizarEnvioConsulta.cs
│   │   │       │   │           ├── CotizarEnvioManejador.cs
│   │   │       │   │           ├── CotizarEnvioRespuesta.cs
│   │   │       │   │           └── CotizarEnvioValidador.cs
│   │   │       │   └── Tarifas/
│   │   │       │       └── Consultas/
│   │   │       │           └── ConsultarTarifaVigente/
│   │   │       │               ├── ConsultarTarifaVigenteConsulta.cs
│   │   │       │               ├── ConsultarTarifaVigenteManejador.cs
│   │   │       │               └── ConsultarTarifaVigenteRespuesta.cs
│   │   │       ├── Comunes/
│   │   │       │   └── Dtos/
│   │   │       │       ├── IdentificadorRecargoDto.cs
│   │   │       │       ├── RecargoDto.cs
│   │   │       │       └── TarifaVigenteDto.cs
│   │   │       └── Especificaciones/
│   │   │           └── Tarifas/
│   │   │               ├── RecargosInicialesEspecificacion.cs
│   │   │               ├── TarifaPorIdEspecificacion.cs
│   │   │               └── TarifaVigenteEspecificacion.cs
│   │   ├── DOTNET_Tarifas_Envios.Aplicacion.csproj
│   │   └── RegistroDependencias.cs
│   ├── DOTNET_Tarifas_Envios.Dominio/
│   │   ├── Comunes/
│   │   │   └── Contratos/
│   │   │       ├── IRepositorioEscritura.cs
│   │   │       ├── IRepositorioLectura.cs
│   │   │       └── IUnidadDeTrabajo.cs
│   │   ├── Modulos/
│   │   │   └── Tarifas/
│   │   │       ├── Modelos/
│   │   │       │   └── Tarifas/
│   │   │       │       ├── Recargo.cs
│   │   │       │       └── Tarifa.cs
│   │   │       ├── ObjetosDeValor/
│   │   │       │   └── Envios/
│   │   │       │       ├── Cotizacion.cs
│   │   │       │       └── DatosPaquete.cs
│   │   │       └── Validaciones/
│   │   │           └── PaqueteNoAdmitidoException.cs
│   │   └── DOTNET_Tarifas_Envios.Dominio.csproj
│   ├── DOTNET_Tarifas_Envios.Persistencia/
│   │   ├── Contextos/
│   │   │   ├── ContextoBase.cs
│   │   │   ├── ContextoEscritura.cs
│   │   │   └── ContextoLectura.cs
│   │   ├── Inicializacion/
│   │   │   ├── DatosIniciales.cs
│   │   │   └── InicializadorBaseDatos.cs
│   │   ├── Mapeos/
│   │   │   ├── MapeoRecargo.cs
│   │   │   └── MapeoTarifa.cs
│   │   ├── Migraciones/
│   │   │   ├── 20261220203238_CrearTarifas.cs
│   │   │   ├── 20261220203238_CrearTarifas.Designer.cs
│   │   │   └── ContextoEscrituraModelSnapshot.cs
│   │   ├── Opciones/
│   │   │   └── OpcionesConexion.cs
│   │   ├── Repositorios/
│   │   │   ├── RepositorioEscritura.cs
│   │   │   └── RepositorioLectura.cs
│   │   ├── DOTNET_Tarifas_Envios.Persistencia.csproj
│   │   └── RegistroDependencias.cs
│   ├── Pruebas/
│   │   ├── DOTNET_Tarifas_Envios.Pruebas.Integracion/
│   │   │   ├── ApiTarifasPruebas.cs
│   │   │   ├── DOTNET_Tarifas_Envios.Pruebas.Integracion.csproj
│   │   │   ├── PersistenciaTarifasPruebas.cs
│   │   │   └── ServidorTarifas.cs
│   │   └── DOTNET_Tarifas_Envios.Pruebas.Unitarias/
│   │       ├── DOTNET_Tarifas_Envios.Pruebas.Unitarias.csproj
│   │       └── TarifaPruebas.cs
│   ├── .dockerignore
│   ├── Dockerfile
│   └── DOTNET_Tarifas_Envios_MS.slnx
├── Entorno/
│   ├── Render/
│   │   └── Preparar.ps1
│   ├── Inicializar.sql
│   ├── openapi.yaml
│   ├── Preparar.ps1
│   ├── PrepararVisualStudio.ps1
│   └── servicios.conf
├── .gitattributes
├── .gitignore
├── compose.yaml
├── README.md
└── render.yaml
```

</details>

## ⚙️ Requisitos previos y bases de datos

| Herramienta | Cuándo se necesita |
|---|---|
| Git, PowerShell y OpenSSL | Preparación en Windows. El script local también busca el ejecutable incluido en Git para Windows. |
| Docker con Compose | Ejecutar el entorno completo o únicamente PostgreSQL. El entorno local usa `postgres:17-alpine` y `nginx:alpine`. |
| SDK de .NET 10 | Restaurar, probar, compilar y ejecutar las soluciones directamente. Visual Studio con soporte para .NET 10 y desarrollo web es opcional. |
| Bash o Git Bash con cURL | Ejecutar los ejemplos de consumo. También se puede importar [OpenAPI 3.0.3](Entorno/openapi.yaml) en Postman. |

PostgreSQL 17 aloja la base `admision_envios`. Npgsql conecta EF Core con cada esquema. `ConnectionStrings:Lectura` y `ConnectionStrings:Escritura` separan los permisos incluso cuando apuntan al mismo servidor. En Compose, PostgreSQL escucha en `postgres:5432` y se publica solo en `127.0.0.1:5449`.

| Esquema | Usuario de lectura | Usuario de escritura | Tablas de negocio |
|---|---|---|---|
| `seguridad` | `lectura_seguridad` | `app_seguridad` | `Usuarios` |
| `tarifas` | `lectura_tarifas` | `app_tarifas` | `Tarifas`, `Recargos` |
| `admision` | `lectura_admision` | `app_admision` | `Ciudades`, `Clientes`, `HistorialCliente`, `Consecutivos`, `Guias`, `DetalleCobro` |

[Inicializar.sql](Entorno/Inicializar.sql) prepara los roles y esquemas. Con `BaseDatos:Inicializar` activo, cada API ejecuta sus migraciones y completa los datos faltantes. La carga inicial incluye las cuentas configuradas, 32 capitales, la tarifa con cinco rangos y el consecutivo de guías. La primera venta de una base recién preparada recibe la guía `1000001`. La persistencia en memoria se usa en pruebas de Seguridad y Tarifas.

<a id="inicio"></a>
## 🚀 Inicio rápido y despliegue local

### 1. Obtener el código

```bash
git clone https://github.com/JorgeQ12/posta-backend.git
cd posta-backend
```

Ejecuta los comandos desde la raíz. Elige una de las dos modalidades para levantar los servicios.

### 2. Ejecutar todo con Docker Compose

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Entorno\Preparar.ps1
docker compose up -d --build
docker compose ps
curl.exe --cacert .local/ca.crt https://localhost:7443/salud
```

Los Dockerfiles restauran las dependencias y publican cada API. Nginx escucha en el puerto 443 del contenedor y publica `https://localhost:7443` en el equipo. Se comunica con cada API por HTTPS en el puerto interno `8443`. Abre [Swagger conjunto](https://localhost:7443/swagger/index.html) o descarga [el contrato combinado](https://localhost:7443/openapi.yaml). Usa `docker compose down` para detener el entorno conservando los datos.

### 3. Ejecutar las API por separado con Visual Studio o la CLI

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Entorno\PrepararVisualStudio.ps1
docker compose up -d --wait postgres
dotnet dev-certs https --trust
dotnet restore DOTNET_Seguridad_MS/DOTNET_Seguridad_MS.slnx
dotnet restore DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios_MS.slnx
dotnet restore DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios_MS.slnx
```

Abre cada solución, selecciona su proyecto `.Api` y pulsa **F5**, o ejecuta cada línea siguiente en una terminal independiente.

```powershell
dotnet run --project DOTNET_Seguridad_MS/DOTNET_Seguridad.Api --launch-profile DOTNET_Seguridad.Api
dotnet run --project DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api --launch-profile DOTNET_Tarifas_Envios.Api
dotnet run --project DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api --launch-profile DOTNET_Admision_Envios.Api
```

| Servicio | Perfil de proyecto | HTTP | HTTPS y Swagger |
|---|---|---|---|
| Seguridad | [DOTNET_Seguridad.Api](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/Properties/launchSettings.json) | `http://localhost:62348` | [https://localhost:62347/swagger/index.html](https://localhost:62347/swagger/index.html) |
| Tarifas | [DOTNET_Tarifas_Envios.Api](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/Properties/launchSettings.json) | `http://localhost:62370` | [https://localhost:62369/swagger/index.html](https://localhost:62369/swagger/index.html) |
| Admisión | [DOTNET_Admision_Envios.Api](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/Properties/launchSettings.json) | `http://localhost:62193` | [https://localhost:62192/swagger/index.html](https://localhost:62192/swagger/index.html) |

Los tres perfiles declaran `commandName=Project`, `ASPNETCORE_ENVIRONMENT=Development` y `launchUrl=swagger/index.html`. Usa HTTPS para conservar la cookie segura. Con las API levantadas directamente, inicia sesión en Seguridad y usa el mismo navegador y el mismo nombre de host `localhost` para las otras dos. El puerto de cada API forma parte del origen admitido por sus peticiones POST y DELETE.

<a id="configuracion"></a>
## 🔐 Configuración, secretos y cadenas de conexión

Las API cargan `appsettings.json` y el archivo del perfil activo. La propiedad `ArchivoPrivado` indica la ubicación de `appsettings.Local.json`. En desarrollo está en el proyecto de cada API. En Docker y Render se monta en `/etc/secrets/appsettings.Local.json`. Si el perfil proporciona una ruta, el archivo es obligatorio y se lee al arrancar. Reinicia la API si lo modificas. Las pruebas usan valores en memoria y omiten la configuración privada.

| Entorno | Configuración por API | Datos privados y acceso |
|---|---|---|
| Visual Studio y CLI | `appsettings.Development.json` y `Properties/launchSettings.json` | [PrepararVisualStudio.ps1](Entorno/PrepararVisualStudio.ps1) genera el JSON local de cada `.Api`. PostgreSQL está en `127.0.0.1:5449`. |
| Docker Compose | `appsettings.Docker.json`, seleccionado con `--environment Docker` | [Preparar.ps1](Entorno/Preparar.ps1) crea un JSON por servicio en `.local/docker/`. Compose monta cada archivo en modo de solo lectura. |
| Render | `appsettings.Production.json` | Carga los archivos privados de cada servicio como Secret Files. Kestrel escucha en HTTP 10000 detrás del proxy HTTPS. |

### Claves de configuración

| Clave | Servicio | Función |
|---|---|---|
| `ConnectionStrings:Lectura`, `ConnectionStrings:Escritura` | Los tres | Dos conexiones completas de Npgsql por servicio. Los JSON de desarrollo y Docker aportan la plantilla sin contraseña. |
| `BaseDatos:Inicializar` | Los tres | Activa la preparación de la base al arrancar. Valor inicial `true`. |
| `OrigenPermitido` | Los tres | Origen HTTPS exacto del cliente, con puerto cuando corresponda y sin barra final. En Compose es `https://localhost:7443`. |
| `Jwt:Emisor`, `Jwt:ClavePublica` | Los tres | Emisor `DOTNET_Seguridad_MS` y ruta a la clave pública RSA para validar tokens. |
| `Jwt:ClavePrivada`, `Jwt:DuracionMinutos` | Seguridad | Clave para firmar y vigencia predeterminada de 15 minutos. Solo Seguridad recibe la clave privada. |
| `Operador:Usuario`, `Operador:Clave`, `Consulta:Usuario`, `Consulta:Clave` | Seguridad | Datos de las cuentas iniciales. Las contraseñas se guardan como hashes en PostgreSQL. |
| `Tarifas:Url`, `Tarifas:TiempoEspera`, `Tarifas:ConexionesMaximas` | Admisión | Cliente de Tarifas. URL local `https://localhost:62369/` o `https://tarifas:8443/` en Compose. Por defecto 5 segundos y 32 conexiones. Producción amplía la espera a 90 segundos. |
| `Kestrel:Endpoints:Https:Url`, `Kestrel:Endpoints:Https:Certificate:Path` y `KeyPath` | Docker | Puerto 8443 y archivos `local.crt` y `local.key` en `/run/secrets`. |
| `Kestrel:Endpoints:Http:Url`, `HttpsEnProxy` | Producción | Puerto 10000 y terminación TLS en el proxy. |
| `Logging:LogLevel` | Los tres | Filtra mensajes generales, de ASP.NET Core y de comandos de EF Core. |

Ejemplo de las plantillas de Admisión en desarrollo. El script añade la contraseña a cada cadena en el archivo privado.

```json
{
  "ConnectionStrings": {
    "Lectura": "Host=127.0.0.1;Port=5449;Database=admision_envios;GSS Encryption Mode=Disable;Username=lectura_admision",
    "Escritura": "Host=127.0.0.1;Port=5449;Database=admision_envios;GSS Encryption Mode=Disable;Username=app_admision"
  }
}
```

### Variables de PostgreSQL y credenciales locales

[Compose](compose.yaml) proporciona a PostgreSQL `POSTGRES_DB`, `POSTGRES_PASSWORD`, `CLAVE_SEGURIDAD`, `CLAVE_ADMISION`, `CLAVE_TARIFAS`, `CLAVE_LECTURA_SEGURIDAD`, `CLAVE_LECTURA_ADMISION` y `CLAVE_LECTURA_TARIFAS`. El archivo `.env` aporta las claves generadas. Conserva fuera de Git ese archivo, los JSON privados, las cookies y el contenido de `.local/`.

Busca la clave de acceso del operador en `Operador.Clave` dentro de `.local/docker/seguridad/appsettings.Local.json` o en el JSON privado de Seguridad si utilizas Visual Studio. Para la cuenta de consulta usa `Consulta.Clave`. Los scripts conservan los archivos existentes. Cambiar los valores de carga inicial no rota las credenciales de cuentas ya creadas.

| Cuenta local | Rol | Permisos |
|---|---|---|
| `operador` | `Operador` | `envios.leer`, `ventas.leer`, `tarifas.leer`, `envios.registrar` |
| `consulta` | `Consulta` | `envios.leer`, `ventas.leer`, `tarifas.leer` |

La cookie se emite con `Path=/`, `Secure`, `HttpOnly` y `SameSite=Strict`. En el navegador las llamadas de negocio deben compartir origen. Los POST y DELETE comprueban la cabecera `Origin`, incluido el inicio de sesión. Los POST requieren `Content-Type: application/json`. Los modelos rechazan propiedades JSON desconocidas.

<a id="api"></a>

## 📡 Endpoints y servicios expuestos y consumidos

Las tres API utilizan Minimal APIs con Carter. Cada módulo registra sus rutas en `AddRoutes`. La columna de responsable identifica la clase que cumple el papel de controlador. Las respuestas de negocio son objetos o listas JSON directos. Los errores se expresan como `ProblemDetails` y pueden incluir `errors` por campo.

### 📊 Tabla general de endpoints y servicios

Las nueve primeras filas cubren las operaciones de negocio. Las siguientes distinguen los puertos de cada servicio, los recursos de desarrollo y las rutas del proxy local. Las llamadas internas de Admisión a Tarifas reutilizan la operación de cotización.

| Método | Ruta | Servicio y responsable | Función | Autorización | Entrada | Respuesta |
|---|---|---|---|---|---|---|
| `POST` | `/api/v1/sesion` | Seguridad · `SesionEndpoints` | Valida el hash de la contraseña y entrega la cookie de sesión. | Pública | Usuario y clave | `200` Sesión |
| `GET` | `/api/v1/sesion` | Seguridad · `SesionEndpoints` | Recupera usuario, vencimiento, rol y permisos. | Sesión válida | Sin cuerpo | `200` Sesión |
| `GET` | `/api/v1/ciudades` | Admisión · `CiudadEndpoints` | Lista las ciudades por nombre. | Sesión con `envios.leer` | Sin cuerpo | `200` Ciudades |
| `GET` | `/api/v1/tarifas/vigente` | Tarifas · `TarifaEndpoints` | Devuelve precios, límites, IVA y rangos de recargo. | Sesión con `tarifas.leer` | Sin cuerpo | `200` Tarifa |
| `POST` | `/api/v1/envios/cotizacion` | Tarifas · `EnvioEndpoints` | Calcula el precio sin registrar una guía. | Sesión con `tarifas.leer` | Paquete | `200` Cotización |
| `POST` | `/api/v1/envios` | Admisión · `EnvioEndpoints` | Revalida el cobro y asigna una guía al registrar la venta. | Sesión con `envios.registrar` | Personas, paquete y total | `201` Envío |
| `GET` | `/api/v1/envios/{numeroGuia}` | Admisión · `EnvioEndpoints` | Recupera los datos originales de la venta. | Sesión con `envios.leer` | Número en la ruta | `200` Envío |
| `GET` | `/api/v1/reportes/ventas` | Admisión · `ReporteEndpoints` | Lista las ventas por número de guía descendente. | Sesión con `ventas.leer` | Página y tamaño | `200` Página de ventas |
| `DELETE` | `/api/v1/sesion` | Seguridad · `SesionEndpoints` | Retira la cookie del navegador. | Sesión válida | Sin cuerpo | `204` Sin cuerpo |
| `GET` | `/salud` | Seguridad · `Program.cs` | Comprobar salud | Pública | Sin cuerpo | `200` `text/plain` |
| `GET` | `/salud` | Tarifas · `Program.cs` | Comprobar salud | Pública | Sin cuerpo | `200` `text/plain` |
| `GET` | `/salud` | Admisión · `Program.cs` | Comprobar salud | Pública | Sin cuerpo | `200` `text/plain` |
| `GET` | `/openapi.yaml` | Seguridad · `DocumentacionApi.cs` | Descargar el contrato | Pública en entorno local | Sin cuerpo | `200` `application/yaml` |
| `GET` | `/openapi.yaml` | Tarifas · `DocumentacionApi.cs` | Descargar el contrato | Pública en entorno local | Sin cuerpo | `200` `application/yaml` |
| `GET` | `/openapi.yaml` | Admisión · `DocumentacionApi.cs` | Descargar el contrato | Pública en entorno local | Sin cuerpo | `200` `application/yaml` |
| `GET` | `/swagger/index.html` | Seguridad · `DocumentacionApi.cs` | Abrir Swagger UI | Pública en entorno local | Sin cuerpo | `200` `text/html` |
| `GET` | `/swagger/index.html` | Tarifas · `DocumentacionApi.cs` | Abrir Swagger UI | Pública en entorno local | Sin cuerpo | `200` `text/html` |
| `GET` | `/swagger/index.html` | Admisión · `DocumentacionApi.cs` | Abrir Swagger UI | Pública en entorno local | Sin cuerpo | `200` `text/html` |
| `GET` | `/` | Nginx · Compose | Redirige al inicio de Swagger UI. | Pública local | Sin cuerpo | `302` Redirección |
| `GET` | `/openapi.yaml` | Nginx · Compose | Sirve el contrato combinado de los tres servicios. | Pública local | Sin cuerpo | `200` YAML |
| `GET` | `/swagger/index.html` | Nginx · Compose | Entrega la interfaz conjunta en Compose. | Pública local | Sin cuerpo | `200` HTML |

### 📑 Detalle de endpoints con cURL, entradas y respuestas

Los comandos de negocio utilizan Bash o Git Bash desde la raíz del backend, con Docker Compose en ejecución. Usa la clave local generada para `Operador.Clave` en `.local/docker/seguridad/appsettings.Local.json` para poder confirmar la venta. Los identificadores, importes y fechas de los ejemplos son ilustrativos. Ejecuta las operaciones en orden y conserva la misma terminal.

```bash
umask 077
read -r -s -p 'Clave local de operador: ' CLAVE_OPERADOR
printf '\n'
```

La primera llamada guarda la cookie en `.local/sesion.txt`. Trátala como una credencial y mantén el archivo fuera del repositorio. En Postman importa [el contrato](Entorno/openapi.yaml), conserva las cookies, confía en la CA local y añade `Origin: https://localhost:7443` a los POST y DELETE.

#### 1. Iniciar sesión

**`POST /api/v1/sesion`** · Seguridad · [SesionEndpoints](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/Endpoints/Seguridad/Sesion/SesionEndpoints.cs) · `IniciarSesionEndpoint.Manejar`

**Autorización** · Acceso público con encabezado `Origin` del navegador.

Valida el hash de la contraseña y entrega la cookie de sesión. El ejemplo identifica la variable que contiene la clave local. Las credenciales incorrectas devuelven `401`. El cuerpo devuelve los datos de la sesión y la cabecera `Set-Cookie` lleva el JWT.

**Entrada**

```json
{
  "usuario": "operador",
  "clave": "${CLAVE_OPERADOR}"
}
```

**Respuesta `200 OK`**

```json
{
  "usuario": "operador",
  "expiraEnUtc": "2026-12-20T18:12:00Z",
  "rol": "Operador",
  "permisos": [
    "envios.leer",
    "ventas.leer",
    "tarifas.leer",
    "envios.registrar"
  ]
}
```

**cURL**

```bash
printf '{"usuario":"operador","clave":"%s"}' "$CLAVE_OPERADOR" | \
  curl --cacert .local/ca.crt -sS -X POST "https://localhost:7443/api/v1/sesion" \
  -c .local/sesion.txt \
  -H "Origin: https://localhost:7443" \
  -H "Accept: application/json" \
  -H "Content-Type: application/json" \
  --data-binary @-
unset CLAVE_OPERADOR
```

#### 2. Consultar la sesión

**`GET /api/v1/sesion`** · Seguridad · [SesionEndpoints](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/Endpoints/Seguridad/Sesion/SesionEndpoints.cs) · `ConsultarSesionEndpoint.Manejar`

**Autorización** · Sesión válida.

Recupera usuario, vencimiento, rol y permisos. La aplicación recupera la sesión al recargarse. Si la cookie falta o expiró, la respuesta es `401`.

**Entrada** · Sin cuerpo ni parámetros.

**Respuesta `200 OK`**

```json
{
  "usuario": "operador",
  "expiraEnUtc": "2026-12-20T18:12:00Z",
  "rol": "Operador",
  "permisos": [
    "envios.leer",
    "ventas.leer",
    "tarifas.leer",
    "envios.registrar"
  ]
}
```

**cURL**

```bash
curl --cacert .local/ca.crt -sS -X GET "https://localhost:7443/api/v1/sesion" \
  -b .local/sesion.txt \
  -H "Accept: application/json"
```

#### 3. Consultar ciudades

**`GET /api/v1/ciudades`** · Admisión · [CiudadEndpoints](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/Endpoints/Admision/Ciudades/CiudadEndpoints.cs) · `ConsultarCiudadesEndpoint.Manejar`

**Autorización** · Sesión con `envios.leer`.

Lista las ciudades por nombre. Los dos selectores usan el mismo catálogo. Conserva los códigos como texto, incluidos los ceros iniciales. Este ejemplo corresponde a las 32 ciudades de la carga inicial.

**Entrada** · Sin cuerpo ni parámetros.

**Respuesta `200 OK`**

```json
[
  {"idCiudad":"81001","nombre":"Arauca"},
  {"idCiudad":"63001","nombre":"Armenia"},
  {"idCiudad":"08001","nombre":"Barranquilla"},
  {"idCiudad":"11001","nombre":"Bogotá"},
  {"idCiudad":"68001","nombre":"Bucaramanga"},
  {"idCiudad":"76001","nombre":"Cali"},
  {"idCiudad":"13001","nombre":"Cartagena"},
  {"idCiudad":"54001","nombre":"Cúcuta"},
  {"idCiudad":"18001","nombre":"Florencia"},
  {"idCiudad":"73001","nombre":"Ibagué"},
  {"idCiudad":"94001","nombre":"Inírida"},
  {"idCiudad":"91001","nombre":"Leticia"},
  {"idCiudad":"17001","nombre":"Manizales"},
  {"idCiudad":"05001","nombre":"Medellín"},
  {"idCiudad":"97001","nombre":"Mitú"},
  {"idCiudad":"86001","nombre":"Mocoa"},
  {"idCiudad":"23001","nombre":"Montería"},
  {"idCiudad":"41001","nombre":"Neiva"},
  {"idCiudad":"52001","nombre":"Pasto"},
  {"idCiudad":"66001","nombre":"Pereira"},
  {"idCiudad":"19001","nombre":"Popayán"},
  {"idCiudad":"99001","nombre":"Puerto Carreño"},
  {"idCiudad":"27001","nombre":"Quibdó"},
  {"idCiudad":"44001","nombre":"Riohacha"},
  {"idCiudad":"88001","nombre":"San Andrés"},
  {"idCiudad":"95001","nombre":"San José del Guaviare"},
  {"idCiudad":"47001","nombre":"Santa Marta"},
  {"idCiudad":"70001","nombre":"Sincelejo"},
  {"idCiudad":"15001","nombre":"Tunja"},
  {"idCiudad":"20001","nombre":"Valledupar"},
  {"idCiudad":"50001","nombre":"Villavicencio"},
  {"idCiudad":"85001","nombre":"Yopal"}
]
```

**cURL**

```bash
curl --cacert .local/ca.crt -sS -X GET "https://localhost:7443/api/v1/ciudades" \
  -b .local/sesion.txt \
  -H "Accept: application/json"
```

#### 4. Consultar la tarifa vigente

**`GET /api/v1/tarifas/vigente`** · Tarifas · [TarifaEndpoints](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/Endpoints/Tarifas/Tarifas/TarifaEndpoints.cs) · `ConsultarTarifaVigenteEndpoint.Manejar`

**Autorización** · Sesión con `tarifas.leer`.

Devuelve precios, límites, IVA y rangos de recargo. Cada rango excluye `desde` e incluye `hasta`. Las tasas son fracciones y el recargo se aplica al flete. Los valores siguientes corresponden a la tarifa inicial.

**Entrada** · Sin cuerpo ni parámetros.

**Respuesta `200 OK`**

```json
{
  "precioBase": 45000,
  "kilosBase": 5,
  "precioKiloExtra": 2000,
  "volumenMaximo": 1.2,
  "valorMaximo": 1500000,
  "porcentajeIva": 0.19,
  "recargos": [
    {
      "desde": 0,
      "hasta": 100000,
      "tasa": 0.01
    },
    {
      "desde": 100000,
      "hasta": 500000,
      "tasa": 0.015
    },
    {
      "desde": 500000,
      "hasta": 750000,
      "tasa": 0.025
    },
    {
      "desde": 750000,
      "hasta": 1000000,
      "tasa": 0.03
    },
    {
      "desde": 1000000,
      "hasta": 1500000,
      "tasa": 0.04
    }
  ]
}
```

**cURL**

```bash
curl --cacert .local/ca.crt -sS -X GET "https://localhost:7443/api/v1/tarifas/vigente" \
  -b .local/sesion.txt \
  -H "Accept: application/json"
```

#### 5. Cotizar un envío

**`POST /api/v1/envios/cotizacion`** · Tarifas · [EnvioEndpoints](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/Endpoints/Tarifas/Envios/EnvioEndpoints.cs) · `CotizarEnvioEndpoint.Manejar`

**Autorización** · Sesión con `tarifas.leer` y encabezado `Origin` del navegador.

Calcula el precio sin registrar una guía. El peso se expresa en kg, las tres dimensiones en metros y el valor en COP. Todos deben ser positivos. El servicio devuelve `422` al superar el volumen o valor permitido. Esta ruta es la única que también acepta el JWT del operador mediante `Authorization: Bearer` en la llamada interna desde Admisión, sin cookie. Mezclar ambas credenciales produce `400`.

**Entrada**

```json
{
  "peso": 4,
  "largo": 0.4,
  "ancho": 0.3,
  "alto": 0.2,
  "valorDeclarado": 80000
}
```

**Respuesta `200 OK`**

```json
{
  "idTarifa": 1,
  "precioBase": 45000,
  "kilosBase": 5,
  "precioKiloExtra": 2000,
  "volumen": 0.024,
  "flete": 45000,
  "tasaRecargo": 0.01,
  "recargo": 450,
  "subtotal": 45450,
  "porcentajeIva": 0.19,
  "iva": 8635.5,
  "total": 54085.5
}
```

**cURL**

```bash
curl --cacert .local/ca.crt -sS -X POST "https://localhost:7443/api/v1/envios/cotizacion" \
  -b .local/sesion.txt \
  -H "Origin: https://localhost:7443" \
  -H "Accept: application/json" \
  -H "Content-Type: application/json" \
  --data-binary '{"peso":4,"largo":0.4,"ancho":0.3,"alto":0.2,"valorDeclarado":80000}'
```

#### 6. Registrar un envío

**`POST /api/v1/envios`** · Admisión · [EnvioEndpoints](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/Endpoints/Admision/Envios/EnvioEndpoints.cs) · `RegistrarEnvioEndpoint.Manejar`

**Autorización** · Sesión con `envios.registrar` y encabezado `Origin` del navegador.

Revalida el cobro y asigna una guía al registrar la venta. Usa el total aceptado tras la cotización. El operador se identifica mediante la sesión. Los tipos `CC` y `NIT` exigen dígitos, `CE` y `Pasaporte` admiten también letras. Cada nombre y apellido va por separado. Omite los segundos nombres o apellidos vacíos. Envía el teléfono como texto numérico y los códigos del catálogo de ciudades. Cada ejecución satisfactoria de este comando crea una venta real en la base local.

**Entrada**

```json
{
  "remitente": {
    "tipoDocumento": "CC",
    "documento": "1000000001",
    "primerNombre": "Ana",
    "primerApellido": "Díaz",
    "telefono": "3000000001",
    "idCiudad": "11001",
    "direccion": "Calle 10 # 15-20"
  },
  "destinatario": {
    "tipoDocumento": "CC",
    "documento": "1000000002",
    "primerNombre": "Luis",
    "primerApellido": "Vega",
    "telefono": "3000000002",
    "idCiudad": "05001",
    "direccion": "Carrera 15 # 8-30"
  },
  "paquete": {
    "peso": 4,
    "largo": 0.4,
    "ancho": 0.3,
    "alto": 0.2,
    "valorDeclarado": 80000
  },
  "totalAceptado": 54085.5
}
```

**Respuesta `201 Created`** · Cabecera `Location: /api/v1/envios/1000001`

```json
{
  "numeroGuia": 1000001,
  "fechaCreacion": "2026-12-20T18:00:00Z",
  "remitente": {
    "tipoDocumento": "CC",
    "documento": "1000000001",
    "primerNombre": "Ana",
    "primerApellido": "Díaz",
    "telefono": "3000000001",
    "idCiudad": "11001",
    "nombreCiudad": "Bogotá",
    "direccion": "Calle 10 # 15-20"
  },
  "destinatario": {
    "tipoDocumento": "CC",
    "documento": "1000000002",
    "primerNombre": "Luis",
    "primerApellido": "Vega",
    "telefono": "3000000002",
    "idCiudad": "05001",
    "nombreCiudad": "Medellín",
    "direccion": "Carrera 15 # 8-30"
  },
  "paquete": {
    "peso": 4,
    "largo": 0.4,
    "ancho": 0.3,
    "alto": 0.2,
    "valorDeclarado": 80000
  },
  "cobro": {
    "volumen": 0.024,
    "flete": 45000,
    "tasaRecargo": 0.01,
    "recargo": 450,
    "subtotal": 45450,
    "porcentajeIva": 0.19,
    "iva": 8635.5,
    "total": 54085.5
  }
}
```

**cURL**

```bash
curl --cacert .local/ca.crt -sS -X POST "https://localhost:7443/api/v1/envios" \
  -b .local/sesion.txt \
  -H "Origin: https://localhost:7443" \
  -H "Accept: application/json" \
  -H "Content-Type: application/json" \
  --data-binary '{"remitente":{"tipoDocumento":"CC","documento":"1000000001","primerNombre":"Ana","primerApellido":"Díaz","telefono":"3000000001","idCiudad":"11001","direccion":"Calle 10 # 15-20"},"destinatario":{"tipoDocumento":"CC","documento":"1000000002","primerNombre":"Luis","primerApellido":"Vega","telefono":"3000000002","idCiudad":"05001","direccion":"Carrera 15 # 8-30"},"paquete":{"peso":4,"largo":0.4,"ancho":0.3,"alto":0.2,"valorDeclarado":80000},"totalAceptado":54085.5}'
```

Si la tarifa cambió, Admisión responde `409 Conflict` y conserva el consecutivo. Muestra el nuevo precio y vuelve a enviar la solicitud con el nuevo `totalAceptado` únicamente cuando el cliente lo acepte. Si Tarifas no está disponible, Admisión devuelve `503`.

```json
{
  "title": "Cambió el precio del envío",
  "status": 409,
  "detail": "Confirma el nuevo valor con el cliente antes de registrar la venta.",
  "cotizacion": {
    "volumen": 0.024,
    "flete": 50000,
    "tasaRecargo": 0.01,
    "recargo": 500,
    "subtotal": 50500,
    "porcentajeIva": 0.19,
    "iva": 9595,
    "total": 60095
  }
}
```

#### 7. Consultar una guía

**`GET /api/v1/envios/{numeroGuia}`** · Admisión · [EnvioEndpoints](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/Endpoints/Admision/Envios/EnvioEndpoints.cs) · `ConsultarEnvioEndpoint.Manejar`

**Autorización** · Sesión con `envios.leer`.

Recupera los datos originales de la venta. Permite volver a imprimir la guía y la factura del remitente sin recalcular la tarifa. Si la guía no existe, devuelve `404`.

**Entrada** · El segmento `numeroGuia` es un entero. Usa el número devuelto al registrar el envío, por ejemplo `1000001`. La petición no lleva cuerpo.

**Respuesta `200 OK`**

```json
{
  "numeroGuia": 1000001,
  "fechaCreacion": "2026-12-20T18:00:00Z",
  "remitente": {
    "tipoDocumento": "CC",
    "documento": "1000000001",
    "primerNombre": "Ana",
    "primerApellido": "Díaz",
    "telefono": "3000000001",
    "idCiudad": "11001",
    "nombreCiudad": "Bogotá",
    "direccion": "Calle 10 # 15-20"
  },
  "destinatario": {
    "tipoDocumento": "CC",
    "documento": "1000000002",
    "primerNombre": "Luis",
    "primerApellido": "Vega",
    "telefono": "3000000002",
    "idCiudad": "05001",
    "nombreCiudad": "Medellín",
    "direccion": "Carrera 15 # 8-30"
  },
  "paquete": {
    "peso": 4,
    "largo": 0.4,
    "ancho": 0.3,
    "alto": 0.2,
    "valorDeclarado": 80000
  },
  "cobro": {
    "volumen": 0.024,
    "flete": 45000,
    "tasaRecargo": 0.01,
    "recargo": 450,
    "subtotal": 45450,
    "porcentajeIva": 0.19,
    "iva": 8635.5,
    "total": 54085.5
  }
}
```

**cURL**

```bash
curl --cacert .local/ca.crt -sS -X GET "https://localhost:7443/api/v1/envios/1000001" \
  -b .local/sesion.txt \
  -H "Accept: application/json"
```

#### 8. Consultar ventas

**`GET /api/v1/reportes/ventas`** · Admisión · [ReporteEndpoints](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/Endpoints/Admision/Reportes/ReporteEndpoints.cs) · `ConsultarVentasEndpoint.Manejar`

**Autorización** · Sesión con `ventas.leer`.

Lista las ventas por número de guía descendente. Cada venta ocupa una fila. Una página sin resultados devuelve `ventas: []`. Utiliza `numeroGuia` para obtener el detalle de impresión.

**Entrada** · Consulta `?pagina=1&tamano=20`. Son parámetros enteros opcionales, mayores que cero. Los valores del ejemplo son los predeterminados. La petición no lleva cuerpo.

**Respuesta `200 OK`**

```json
{
  "pagina": 1,
  "tamano": 20,
  "totalRegistros": 1,
  "ventas": [
    {
      "numeroGuia": 1000001,
      "fechaCreacion": "2026-12-20T18:00:00Z",
      "origen": {
        "ciudad": "Bogotá",
        "direccion": "Calle 10 # 15-20"
      },
      "destino": {
        "ciudad": "Medellín",
        "direccion": "Carrera 15 # 8-30"
      },
      "peso": 4,
      "valorDeclarado": 80000
    }
  ]
}
```

**cURL**

```bash
curl --cacert .local/ca.crt -sS -X GET "https://localhost:7443/api/v1/reportes/ventas?pagina=1&tamano=20" \
  -b .local/sesion.txt \
  -H "Accept: application/json"
```

#### 9. Cerrar sesión

**`DELETE /api/v1/sesion`** · Seguridad · [SesionEndpoints](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/Endpoints/Seguridad/Sesion/SesionEndpoints.cs) · `CerrarSesionEndpoint.Manejar`

**Autorización** · Sesión válida y encabezado `Origin` del navegador.

Retira la cookie del navegador. La respuesta caduca la cookie y cURL actualiza su archivo local. Una nueva consulta de sesión con ese archivo devuelve `401`.

**Entrada** · Sin cuerpo ni parámetros.

**Respuesta `204 No Content`** · Sin cuerpo ni JSON.

**cURL**

```bash
curl --cacert .local/ca.crt -sS -X DELETE "https://localhost:7443/api/v1/sesion" \
  -b .local/sesion.txt \
  -c .local/sesion.txt \
  -H "Origin: https://localhost:7443" \
  -o /dev/null -w "HTTP %{http_code}\n"
```

Las siguientes llamadas directas usan los tres perfiles de desarrollo y el certificado confiable de .NET. En Compose, `https://localhost:7443/salud` corresponde solo a Admisión por la ruta predeterminada del proxy.

#### 10. Comprobar salud en Seguridad

**`GET /salud`** · [Seguridad · Program.cs](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/Program.cs) · Pública.

**Entrada** · Sin cuerpo ni parámetros. Perfil `DOTNET_Seguridad.Api` en HTTPS local.

**Respuesta** · `200 OK` con `Healthy` en texto plano. El registro de salud comprueba que la aplicación responde. No incluye una consulta a la base ni al resto de servicios.

```bash
curl -sS -X GET "https://localhost:62347/salud" -H "Accept: text/plain"
```

#### 11. Comprobar salud en Tarifas

**`GET /salud`** · [Tarifas · Program.cs](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/Program.cs) · Pública.

**Entrada** · Sin cuerpo ni parámetros. Perfil `DOTNET_Tarifas_Envios.Api` en HTTPS local.

**Respuesta** · `200 OK` con `Healthy` en texto plano. El registro de salud comprueba que la aplicación responde. No incluye una consulta a la base ni al resto de servicios.

```bash
curl -sS -X GET "https://localhost:62369/salud" -H "Accept: text/plain"
```

#### 12. Comprobar salud en Admisión

**`GET /salud`** · [Admisión · Program.cs](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/Program.cs) · Pública.

**Entrada** · Sin cuerpo ni parámetros. Perfil `DOTNET_Admision_Envios.Api` en HTTPS local.

**Respuesta** · `200 OK` con `Healthy` en texto plano. El registro de salud comprueba que la aplicación responde. No incluye una consulta a la base ni al resto de servicios.

```bash
curl -sS -X GET "https://localhost:62192/salud" -H "Accept: text/plain"
```

#### 13. Descargar el contrato en Seguridad

**`GET /openapi.yaml`** · [Seguridad · DocumentacionApi.cs](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/Configuracion/DocumentacionApi.cs) · Pública en entorno local.

**Entrada** · Sin cuerpo ni parámetros. Perfil `DOTNET_Seguridad.Api` en HTTPS local.

**Respuesta** · El cuerpo `200 OK` es el [YAML de Seguridad](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/wwwroot/openapi.yaml), que empieza con `openapi: 3.0.3`.

```bash
curl -sS -X GET "https://localhost:62347/openapi.yaml" -H "Accept: application/yaml"
```

#### 14. Descargar el contrato en Tarifas

**`GET /openapi.yaml`** · [Tarifas · DocumentacionApi.cs](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/Configuracion/DocumentacionApi.cs) · Pública en entorno local.

**Entrada** · Sin cuerpo ni parámetros. Perfil `DOTNET_Tarifas_Envios.Api` en HTTPS local.

**Respuesta** · El cuerpo `200 OK` es el [YAML de Tarifas](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/wwwroot/openapi.yaml), que empieza con `openapi: 3.0.3`.

```bash
curl -sS -X GET "https://localhost:62369/openapi.yaml" -H "Accept: application/yaml"
```

#### 15. Descargar el contrato en Admisión

**`GET /openapi.yaml`** · [Admisión · DocumentacionApi.cs](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/Configuracion/DocumentacionApi.cs) · Pública en entorno local.

**Entrada** · Sin cuerpo ni parámetros. Perfil `DOTNET_Admision_Envios.Api` en HTTPS local.

**Respuesta** · El cuerpo `200 OK` es el [YAML de Admisión](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/wwwroot/openapi.yaml), que empieza con `openapi: 3.0.3`.

```bash
curl -sS -X GET "https://localhost:62192/openapi.yaml" -H "Accept: application/yaml"
```

#### 16. Abrir Swagger UI en Seguridad

**`GET /swagger/index.html`** · [Seguridad · DocumentacionApi.cs](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/Configuracion/DocumentacionApi.cs) · Pública en entorno local.

**Entrada** · Sin cuerpo ni parámetros. Perfil `DOTNET_Seguridad.Api` en HTTPS local.

**Respuesta** · El cuerpo `200 OK` contiene la página HTML de Swagger UI. Abre [la interfaz de Seguridad](https://localhost:62347/swagger/index.html) para consultar el contrato del servicio.

```bash
curl -sS -X GET "https://localhost:62347/swagger/index.html" -H "Accept: text/html"
```

#### 17. Abrir Swagger UI en Tarifas

**`GET /swagger/index.html`** · [Tarifas · DocumentacionApi.cs](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/Configuracion/DocumentacionApi.cs) · Pública en entorno local.

**Entrada** · Sin cuerpo ni parámetros. Perfil `DOTNET_Tarifas_Envios.Api` en HTTPS local.

**Respuesta** · El cuerpo `200 OK` contiene la página HTML de Swagger UI. Abre [la interfaz de Tarifas](https://localhost:62369/swagger/index.html) para consultar el contrato del servicio.

```bash
curl -sS -X GET "https://localhost:62369/swagger/index.html" -H "Accept: text/html"
```

#### 18. Abrir Swagger UI en Admisión

**`GET /swagger/index.html`** · [Admisión · DocumentacionApi.cs](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/Configuracion/DocumentacionApi.cs) · Pública en entorno local.

**Entrada** · Sin cuerpo ni parámetros. Perfil `DOTNET_Admision_Envios.Api` en HTTPS local.

**Respuesta** · El cuerpo `200 OK` contiene la página HTML de Swagger UI. Abre [la interfaz de Admisión](https://localhost:62192/swagger/index.html) para consultar el contrato del servicio.

```bash
curl -sS -X GET "https://localhost:62192/swagger/index.html" -H "Accept: text/html"
```

#### 19. Abrir la raíz del proxy

**`GET /`** · [Nginx local](Entorno/servicios.conf) · Pública en Compose.

**Entrada** · Sin cuerpo ni parámetros. Redirige al inicio de Swagger UI.

**Respuesta** · `302 Found` y `Location: /swagger/index.html` sin datos de negocio.

```bash
curl --cacert .local/ca.crt -sS -i -X GET "https://localhost:7443/"
```

#### 20. Descargar el contrato combinado

**`GET /openapi.yaml`** · [Nginx local](Entorno/servicios.conf) · Pública en Compose.

**Entrada** · Sin cuerpo ni parámetros. Sirve el contrato combinado de los tres servicios.

**Respuesta** · `200 OK` con [el archivo YAML](Entorno/openapi.yaml) que empieza por `openapi: 3.0.3`.

```bash
curl --cacert .local/ca.crt -sS -i -X GET "https://localhost:7443/openapi.yaml"
```

#### 21. Abrir Swagger conjunto

**`GET /swagger/index.html`** · [Nginx local](Entorno/servicios.conf) · Pública en Compose.

**Entrada** · Sin cuerpo ni parámetros. Entrega la interfaz conjunta en Compose.

**Respuesta** · `200 OK` con HTML. El proxy reenvía la interfaz a Seguridad y sirve el contrato conjunto desde `/openapi.yaml`.

```bash
curl --cacert .local/ca.crt -sS -i -X GET "https://localhost:7443/swagger/index.html"
```

<a id="pruebas"></a>
## 🧪 Pruebas

Cada solución incluye pruebas unitarias y de integración con xUnit. Desde la raíz, ejecuta los tres comandos para cubrir las seis suites.

```powershell
dotnet test DOTNET_Seguridad_MS/DOTNET_Seguridad_MS.slnx -c Release
dotnet test DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios_MS.slnx -c Release
dotnet test DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios_MS.slnx -c Release
```

| Solución | Casos comprobados |
|---|---|
| Seguridad | Credenciales, sesión HTTP, permisos y persistencia de cuentas. |
| Tarifas | Cálculo de flete y recargos, límites, respuestas HTTP y persistencia de parámetros. |
| Admisión | Registro de guías, autorización, cliente de Tarifas, modelo PostgreSQL y separación de conexiones. |

Las pruebas de integración emplean servidores de prueba y sustituciones de dependencias. Los ejemplos cURL permiten verificar el recorrido completo con PostgreSQL y los contenedores reales. Los manifiestos no incluyen un recolector de cobertura.

<a id="despliegue"></a>
## 📦 Despliegue y CI/CD

### Publicar los binarios

```powershell
dotnet publish DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/DOTNET_Seguridad.Api.csproj -c Release -o .local/publicacion/DOTNET_Seguridad
dotnet publish DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/DOTNET_Tarifas_Envios.Api.csproj -c Release -o .local/publicacion/DOTNET_Tarifas_Envios
dotnet publish DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/DOTNET_Admision_Envios.Api.csproj -c Release -o .local/publicacion/DOTNET_Admision_Envios
```

Cada servicio también dispone de un Dockerfile de dos etapas. La imagen de compilación es `mcr.microsoft.com/dotnet/sdk:10.0` y la de ejecución es `mcr.microsoft.com/dotnet/aspnet:10.0`. El repositorio declara el entorno local en [compose.yaml](compose.yaml) y el [Blueprint de Render](render.yaml). No hay un pipeline de Azure DevOps ni un flujo de GitHub Actions versionados.

### Preparar Render

1. Abre el [Blueprint de posta-backend](https://render.com/deploy?repo=https://github.com/JorgeQ12/posta-backend). El manifiesto declara `posta-datos` y tres servicios Docker, `posta-seguridad`, `posta-tarifas` y `posta-admision`. Cada servicio usa como raíz la carpeta de su microservicio. El manifiesto describe la infraestructura y no acredita que esté desplegada.
2. Obtén los hosts interno y externo de PostgreSQL, el origen HTTPS definitivo del frontend y la URL HTTPS de Tarifas. Para la preparación desde el equipo local, limita temporalmente el acceso externo a la IP de ese equipo.
3. Con Docker y OpenSSL disponibles, ejecuta [Preparar.ps1 de Render](Entorno/Render/Preparar.ps1). Escribe la clave de `posta_admin` cuando se solicite. Vuelve a cerrar el acceso externo a PostgreSQL al terminar.

```powershell
$interno = Read-Host "Host interno de PostgreSQL"
$externo = Read-Host "Host externo de PostgreSQL"
$origen = Read-Host "Origen HTTPS del frontend"
$urlTarifas = Read-Host "URL HTTPS de Tarifas"
.\Entorno\Render\Preparar.ps1 -HostPostgres $interno -HostExterno $externo -OrigenPermitido $origen -UrlTarifas $urlTarifas
```

4. En **Secret Files** de cada servicio sube únicamente los archivos de su carpeta correspondiente en `.local/render/seguridad`, `.local/render/tarifas` o `.local/render/admision`. Despliega y comprueba `GET /salud` en las tres URL públicas.
5. Configura el proxy del frontend con las rutas de Seguridad y Tarifas antes de la regla general de Admisión. Redirige `/api/v1/sesion` a Seguridad, `/api/v1/tarifas/vigente` y `/api/v1/envios/cotizacion` a Tarifas y el resto de `/api/v1/` a Admisión. Verifica el inicio de sesión, la cotización y el reporte desde el origen autorizado.

<a id="dependencias"></a>

## 🛠️ Dependencias y librerías clave

Inventario de referencias directas de los 20 proyectos. Las siglas **A**, **S** y **T** identifican Admisión, Seguridad y Tarifas. **P.** corresponde a los proyectos de pruebas. Cada versión declarada ocupa una fila. El proyecto de integración de Admisión también referencia el marco compartido `Microsoft.AspNetCore.App` de .NET 10.

| Paquete NuGet | Versión declarada | Proyectos | Uso |
|---|---|---|---|
| `Ardalis.Specification.EntityFrameworkCore` | `9.3.1` | Persistencia (todas) | Aplica las especificaciones a consultas de EF Core. |
| `Ardalis.Specification` | `9.3.1` | Aplicacion (A, T) · Dominio (todas) | Define filtros, órdenes y proyecciones para los repositorios. |
| `Carter` | `10.0.0` | Api (todas) | Organiza las rutas de Minimal APIs en módulos `ICarterModule`. |
| `FluentValidation.DependencyInjectionExtensions` | `12.1.1` | Aplicacion (todas) | Registra los validadores de cada caso de uso por inyección de dependencias. |
| `FluentValidation` | `12.1.1` | Aplicacion (T) | Expresa las reglas de validación de las consultas de Tarifas. |
| `MediatR` | `12.5.0` | Aplicacion (todas) | Despacha comandos y consultas a sus manejadores. |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | `10.0.8` | Api (todas) | Valida el JWT y crea la identidad usada por las políticas de acceso. |
| `Microsoft.AspNetCore.Mvc.Testing` | `10.0.8` | P. Integración (todas) | Levanta el servidor de prueba con `WebApplicationFactory`. |
| `Microsoft.Bcl.Cryptography` | `10.0.16` | Autenticacion (S) | Proporciona soporte criptográfico de .NET para las operaciones de firma. |
| `Microsoft.EntityFrameworkCore.Design` | `10.0.8` | Api (todas) · Persistencia (A, T) | Herramientas de diseño y migraciones de EF Core. |
| `Microsoft.EntityFrameworkCore.InMemory` | `10.0.8` | P. Integración (S, T) | Sustituye los contextos de base de datos en las pruebas de integración. |
| `Microsoft.EntityFrameworkCore.Relational` | `10.0.8` | Persistencia (todas) | Proporciona migraciones, transacciones y mapeos relacionales. |
| `Microsoft.EntityFrameworkCore` | `10.0.8` | Persistencia (A, T) | Proporciona los contextos, el seguimiento de entidades y la persistencia. |
| `Microsoft.Extensions.Configuration.Abstractions` | `10.0.8` | Persistencia (A) | Permite leer la configuración de persistencia sin acoplarla a su origen. |
| `Microsoft.Extensions.Configuration.Binder` | `10.0.16` | Autenticacion (S) | Enlaza las opciones de emisión y firma del JWT. |
| `Microsoft.Extensions.Configuration.Binder` | `10.0.8` | Persistencia (S) | Enlaza la configuración de cuentas de carga inicial. |
| `Microsoft.Extensions.Identity.Core` | `10.0.16` | Autenticacion (S) | Genera y verifica los hashes de las contraseñas con `PasswordHasher`. |
| `Microsoft.IdentityModel.JsonWebTokens` | `8.25.0` | Autenticacion (S) | Crea los tokens con credenciales de firma y claims del usuario. |
| `Microsoft.NET.Test.Sdk` | `17.11.1` | P. Integración (todas) · P. Unitarias (todas) | Ejecuta las suites mediante la plataforma de pruebas de .NET. |
| `Moq` | `4.20.72` | P. Unitarias (A) | Simula dependencias de los manejadores de Admisión. |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | `10.0.3` | Persistencia (todas) | Conecta EF Core con PostgreSQL mediante Npgsql. |
| `Swashbuckle.AspNetCore.SwaggerUI` | `10.1.7` | Api (todas) | Publica Swagger UI sobre los contratos YAML de cada API. |
| `xunit.runner.visualstudio` | `2.8.2` | P. Integración (A, T) · P. Unitarias (A, T) | Permite descubrir y ejecutar casos de xUnit en Visual Studio y la CLI. |
| `xunit.runner.visualstudio` | `3.1.5` | P. Integración (S) · P. Unitarias (S) | Permite descubrir y ejecutar las pruebas de Seguridad en Visual Studio y la CLI. |
| `xunit` | `2.9.3` | P. Integración (todas) · P. Unitarias (todas) | Define las pruebas unitarias y de integración y sus aserciones. |

<a id="diagnostico"></a>
## ⚠️ Solución de problemas frecuentes

| Síntoma | Qué revisar |
|---|---|
| Faltan claves o falla la conexión a PostgreSQL | Ejecuta el script del entorno y revisa el par de cadenas privadas de cada API. Comprueba el estado con `docker compose ps` y el arranque con `docker compose logs --tail 60 postgres`. Una base existente conserva sus usuarios y contraseñas. |
| El navegador o cURL rechazan el certificado | Para Compose usa la CA de esta instalación con `--cacert .local/ca.crt`. Para los perfiles de .NET ejecuta `dotnet dev-certs https --trust`. |
| `400` o `415` | Revisa el JSON, los tipos, los campos opcionales y el encabezado de contenido. Para la cotización interna envía una única credencial. |
| `401` | Repite el inicio de sesión y conserva la cookie en las solicitudes siguientes. Comprueba la vigencia del token y la correspondencia de claves RSA. |
| `403` | Revisa el permiso requerido y la coincidencia exacta de `Origin` con `OrigenPermitido`. La cuenta de consulta no registra ventas. |
| `404` al reimprimir | Usa el número recibido en la respuesta `201` o consulta el reporte de esa misma base. |
| `409` al confirmar | Muestra el precio nuevo y solicita aceptación antes de reenviar la venta. |
| `422` | Contrasta volumen y valor declarado con la tarifa vigente. Con la carga inicial los máximos son 1,2 m³ y $1.500.000. |
| `503` durante el registro | Comprueba la salud de Tarifas, el certificado y `Tarifas:Url`. Revisa `docker compose logs --tail 60 admision tarifas`. Las guías anteriores se pueden consultar sin cotizar otra vez. |

## 📞 Contacto y soporte

Registra incidencias en [GitHub Issues de posta-backend](https://github.com/JorgeQ12/posta-backend/issues). Incluye el servicio, el entorno, la ruta, el estado HTTP, pasos reproducibles y registros depurados. Retira los datos personales, cookies, tokens y contraseñas antes de adjuntar información.
