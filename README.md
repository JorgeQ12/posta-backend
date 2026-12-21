<h1 align="center">Posta · Admisión de envíos</h1>
<p align="center"><strong>Backend · Seguridad, tarifas y admisión</strong></p>
<p align="center">
  <a href="https://dotnet.microsoft.com/"><img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4"></a>
  <a href="#arquitectura"><img alt="Arquitectura hexagonal" src="https://img.shields.io/badge/Arquitectura-Hexagonal-166534"></a>
  <a href="https://www.postgresql.org/"><img alt="PostgreSQL 17" src="https://img.shields.io/badge/PostgreSQL-17-336791"></a>
</p>
<p align="center">
  <a href="#inicio">Inicio rápido</a> &nbsp;·&nbsp; <a href="#arquitectura">Arquitectura</a> &nbsp;·&nbsp; <a href="#secuencias">Secuencias</a> &nbsp;·&nbsp; <a href="#api">Contrato HTTP</a> &nbsp;·&nbsp; <a href="#pruebas">Pruebas</a> &nbsp;·&nbsp; <a href="#despliegue">Render</a>
</p>

Posta permite cotizar paquetes, registrar ventas y recuperar la guía y los datos de facturación de cada envío. Tres microservicios de .NET 10 separan la sesión, las tarifas y la admisión. El [cliente Angular](https://github.com/JorgeQ12/Angular_Admision_Envios) utiliza los importes y direcciones que quedaron registrados en cada venta para imprimir sus documentos.

| Para empezar | Dónde ir |
|---|---|
| Abrir la aplicación | [Posta en Vercel](https://angular-admision-envios.vercel.app) · [Inicio local con Visual Studio](#inicio) |
| Comprobar los servicios en Render | [Seguridad](https://posta-seguridad.onrender.com/salud) · [Tarifas](https://posta-tarifas.onrender.com/salud) · [Admisión](https://posta-admision.onrender.com/salud) |
| Entender una venta o un cambio de precio | [Diagramas de secuencia](#secuencias) · [Ejemplos HTTP](#api) |
| Revisar la implementación | [Estructura del repositorio](#estructura) · [Frontend Angular](https://github.com/JorgeQ12/Angular_Admision_Envios) |

[Configuración](#configuracion) · [Dependencias](#dependencias) · [Diagnóstico](#diagnostico)

<a id="inicio"></a>
## Inicio rápido

### 1. Preparar las tres API

Clona [posta-backend](https://github.com/JorgeQ12/posta-backend) desde Visual Studio. Usa las herramientas de ASP.NET y el SDK de .NET 10. Necesitas una base PostgreSQL disponible y un par de claves RSA en formato PEM para desarrollo.

| Servicio | Solución | Plantilla | Perfil y puertos HTTP / HTTPS |
|---|---|---|---|
| Seguridad | [DOTNET_Seguridad_MS.slnx](DOTNET_Seguridad_MS/DOTNET_Seguridad_MS.slnx) | [appsettings.example.json](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/appsettings.example.json) | [DOTNET_Seguridad.Api](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/Properties/launchSettings.json) · `62348` / [62347](https://localhost:62347/swagger/index.html) |
| Tarifas | [DOTNET_Tarifas_Envios_MS.slnx](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios_MS.slnx) | [appsettings.example.json](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/appsettings.example.json) | [DOTNET_Tarifas_Envios.Api](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/Properties/launchSettings.json) · `62370` / [62369](https://localhost:62369/swagger/index.html) |
| Admisión | [DOTNET_Admision_Envios_MS.slnx](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios_MS.slnx) | [appsettings.example.json](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/appsettings.example.json) | [DOTNET_Admision_Envios.Api](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/Properties/launchSettings.json) · `62193` / [62192](https://localhost:62192/swagger/index.html) |

1. Dentro de cada proyecto `.Api`, copia su plantilla como **`appsettings.Local.json`** en la misma carpeta. Completa `ConnectionStrings:Lectura` y `ConnectionStrings:Escritura` con los datos de [tu base y sus permisos](#configuracion).
2. Usa la misma clave pública en los tres servicios y la privada solo en Seguridad. Las plantillas esperan `.local/jwt.pub` y `.local/jwt.key` en la raíz del repositorio. Si están en otra ubicación, cambia las rutas en cada archivo privado.
3. En Seguridad, define `Operador:Clave` y `Consulta:Clave` para la carga inicial. Conserva los nombres `operador` y `consulta` para seguir los ejemplos.

> [!IMPORTANT]
> Solo se versiona `appsettings.example.json` por servicio. Guarda las credenciales y claves fuera de Git. [`.gitignore`](.gitignore) excluye los archivos privados, la carpeta `.local/` y los archivos `*.cookies`.

### 2. Iniciar con Visual Studio

Abre la solución del servicio, selecciona el perfil del proyecto `.Api` y pulsa **F5**. Acepta el certificado HTTPS de desarrollo si Visual Studio lo solicita. El perfil usa `--environment Development --ArchivoPrivado appsettings.Local.json` y abre Swagger. Cada API aplica sus migraciones pendientes y agrega los datos iniciales que falten.

Puedes depurar cada servicio por separado. Para registrar una venta, abre las tres soluciones en instancias distintas de Visual Studio y deja las tres API en ejecución.

### 3. Probar una venta

Usa las tres pestañas de Swagger en **el mismo navegador**, siempre con `https://localhost`. La cookie segura se comparte entre los puertos del mismo host.

1. En [Seguridad](https://localhost:62347/swagger/index.html), inicia sesión con `POST /api/v1/sesion` y la cuenta `operador`.
2. En [Tarifas](https://localhost:62369/swagger/index.html), ejecuta `POST /api/v1/envios/cotizacion`. Con la tarifa inicial, el [ejemplo de 4 kg](#operacion-5) da **$54.085,50**.
3. En [Admisión](https://localhost:62192/swagger/index.html), consulta las ciudades y registra el envío con `POST /api/v1/envios`. Usa el total de la cotización en `totalAceptado`. Consulta la guía devuelta en `GET /api/v1/envios/{numeroGuia}`.
4. Cierra la sesión en Seguridad con `DELETE /api/v1/sesion`.

Para usar la interfaz de Posta en tu equipo, sigue el [manual de Angular](https://github.com/JorgeQ12/Angular_Admision_Envios). El cliente local distribuye las solicitudes entre los tres perfiles HTTPS.

<a id="arquitectura"></a>
## Arquitectura

| Servicio | Responsabilidad | Solución | Contrato |
|---|---|---|---|
| Seguridad | Autentica al usuario, emite la cookie y permite consultar y cerrar la sesión. | [DOTNET_Seguridad_MS](DOTNET_Seguridad_MS/DOTNET_Seguridad_MS.slnx) | [YAML](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/wwwroot/openapi.yaml) |
| Tarifas | Lee la configuración vigente, valida el paquete y liquida el cobro. | [DOTNET_Tarifas_Envios_MS](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios_MS.slnx) | [YAML](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/wwwroot/openapi.yaml) |
| Admisión | Consulta ciudades, valida el importe con Tarifas, registra la guía y entrega el reporte. | [DOTNET_Admision_Envios_MS](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios_MS.slnx) | [YAML](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/wwwroot/openapi.yaml) |

### Comunicación entre servicios

```mermaid
graph TD
    C["Angular"] -->|HTTPS| W["Servidor local de Angular o Vercel"]
    W -->|Sesión| S["Seguridad"]
    W -->|Tarifa y cotización| T["Tarifas"]
    W -->|Ciudades, envíos y ventas| A["Admisión"]
    D["Swagger o cURL local"] -->|62347| S
    D -->|62369| T
    D -->|62192| A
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

<a id="secuencias"></a>
## Diagramas de secuencia

### De la cotización a la guía

El cliente confirma un importe, pero el precio puede cambiar mientras completa el formulario. Admisión consulta de nuevo a Tarifas antes de asignar una guía. Si el importe cambió, responde con el nuevo desglose para pedir otra confirmación.

```mermaid
sequenceDiagram
    autonumber
    participant C as Angular
    participant T as Tarifas
    participant A as Admisión
    participant BD as PostgreSQL
    C->>T: Cotizar el paquete
    T->>BD: Leer valores y rangos vigentes
    BD-->>T: Tarifa y recargos
    T-->>C: Flete, recargo, IVA y total
    C->>A: Registrar el envío con el total aceptado
    A->>BD: Verificar las ciudades
    A->>T: Volver a cotizar con el JWT del operador
    T->>BD: Leer los parámetros actuales
    T-->>A: Importe recalculado
    alt El importe cambió
        A-->>C: 409 · Revisar el nuevo total
    else El importe coincide
        A->>BD: Abrir transacción serializable
        A->>BD: Resolver historiales y tomar el siguiente número
        A->>BD: Guardar guía y detalle del cobro
        BD-->>A: Transacción confirmada
        A-->>C: 201 · Envío con número de guía
    end
```

<details>
<summary><strong>Cómo se inicializan los esquemas y qué pasa al reiniciar</strong></summary>

Una vez preparados los esquemas y permisos, cada servicio ejecuta sus propias migraciones. Con la inicialización habilitada, un segundo arranque conserva los cambios hechos sobre la tarifa y el último número asignado.

```mermaid
sequenceDiagram
    participant API as Cada API
    participant P as Persistencia
    participant BD as PostgreSQL
    API->>P: Inicializar la base
    P->>BD: Aplicar migraciones pendientes de EF Core
    loop Datos iniciales de este servicio
        P->>BD: Buscar por identificador o código
        alt Falta el registro
            P->>BD: Insertar el valor inicial
        else Ya existe
            Note over P,BD: Conservar el valor actual
        end
    end
    P-->>API: Inicialización completa
    Note over API,BD: Seguridad crea usuarios, Tarifas carga precios y rangos
    Note over API,BD: Admisión carga las capitales y el consecutivo
```

</details>

<details>
<summary><strong>Qué valida cada servicio después de iniciar sesión</strong></summary>

El navegador conserva la cookie de sesión. Las API validan la firma con la clave pública y comprueban el permiso exigido por cada operación.

```mermaid
sequenceDiagram
    participant C as Navegador
    participant S as Seguridad
    participant BD as PostgreSQL
    participant API as Admisión o Tarifas
    C->>S: POST /api/v1/sesion
    S->>BD: Buscar la cuenta por usuario
    BD-->>S: Cuenta y hash de contraseña
    alt Credenciales incorrectas
        S-->>C: 401 · Acceso denegado
    else Credenciales válidas
        S->>S: Firmar JWT con rol y permisos
        S-->>C: 200 · Datos de sesión y cookie HttpOnly
        C->>API: Solicitud con cookie
        API->>API: Validar JWT y permisos
        alt Sesión ausente o vencida
            API-->>C: 401 · Iniciar sesión
        else Falta el permiso requerido
            API-->>C: 403 · Operación no autorizada
        else Acceso permitido
            API-->>C: Resultado de la operación
        end
    end
```

</details>

<details>
<summary><strong>Cómo se reimprime una venta aunque cambien los precios o la dirección</strong></summary>

```mermaid
sequenceDiagram
    participant C as Angular
    participant A as Admisión
    participant BD as PostgreSQL
    C->>A: GET /api/v1/reportes/ventas
    A->>BD: Buscar ventas por página
    BD-->>A: Ventas ordenadas por número de guía
    A-->>C: Resumen y paginación
    C->>A: GET /api/v1/envios/{numeroGuia}
    A->>BD: Leer la guía, los historiales y el cobro original
    alt Existe la guía
        BD-->>A: Datos guardados al confirmar la venta
        A-->>C: 200 · Detalle del envío
        C->>C: Imprimir la guía o la factura del remitente
    else No existe
        A-->>C: 404 · Guía no encontrada
    end
```

</details>

<a id="estructura"></a>
### Estructura del repositorio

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
│   │   ├── appsettings.example.json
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
│   │   ├── appsettings.example.json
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
│   │   ├── appsettings.example.json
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
├── .gitattributes
├── .gitignore
└── README.md
```

</details>

<a id="configuracion"></a>
## Configuración y base de datos

### Conexiones y permisos

Las plantillas usan PostgreSQL 17 en `127.0.0.1:5432` y la base `admision_envios` como ejemplo. La base y sus usuarios deben existir antes de iniciar las API. Ajusta servidor, puerto, base, usuarios y contraseñas según tu instalación.

| Esquema | Lectura | Escritura y migraciones | Tablas de negocio |
|---|---|---|---|
| `seguridad` | `lectura_seguridad` | `app_seguridad` | `Usuarios` |
| `tarifas` | `lectura_tarifas` | `app_tarifas` | `Tarifas`, `Recargos` |
| `admision` | `lectura_admision` | `app_admision` | `Ciudades`, `Clientes`, `HistorialCliente`, `Consecutivos`, `Guias`, `DetalleCobro` |

- **Lectura** requiere acceso al esquema y `SELECT` en las tablas que consulta, incluidas las nuevas tablas que creen las migraciones.
- **Escritura** requiere leer y modificar datos y ejecutar las operaciones DDL de EF Core en el esquema del servicio. Si el esquema aún no existe, el usuario necesita permiso para crearlo en la base.
- **Solo en desarrollo** puedes usar el mismo propietario en ambas cadenas. Conserva las dos entradas para que funcionen los contextos de lectura y escritura.

Ejemplo parcial para Admisión. Sustituye los marcadores en tu archivo privado.

```json
{
  "ConnectionStrings": {
    "Lectura": "Host=127.0.0.1;Port=5432;Database=admision_envios;Username=lectura_admision;Password=<clave-lectura>",
    "Escritura": "Host=127.0.0.1;Port=5432;Database=admision_envios;Username=app_admision;Password=<clave-escritura>"
  }
}
```

### Configuración de cada servicio

`ArchivoPrivado` indica el JSON que la API lee al arrancar. La ruta del perfil de Visual Studio se resuelve desde el directorio del proyecto `.Api`. Reinicia el servicio al editar el archivo.

| Propiedad | Servicio | Valor local o propósito |
|---|---|---|
| `ConnectionStrings:Lectura` y `ConnectionStrings:Escritura` | Todos | Dos cadenas Npgsql completas. |
| `BaseDatos:Inicializar` | Todos | `true` aplica migraciones pendientes y carga los registros que faltan. |
| `OrigenPermitido` | Todos | Origen HTTPS exacto de cada Swagger, incluido el puerto, sin barra final. |
| `Jwt:Emisor` y `Jwt:ClavePublica` | Todos | `DOTNET_Seguridad_MS` y `../../.local/jwt.pub`. |
| `Jwt:ClavePrivada` y `Jwt:DuracionMinutos` | Seguridad | `../../.local/jwt.key` y 15 minutos de vigencia. |
| `Operador` y `Consulta` | Seguridad | Cada cuenta inicial tiene `Usuario` y `Clave`. Los nombres deben ser distintos. |
| `Tarifas:Url`, `Tarifas:TiempoEspera` y `Tarifas:ConexionesMaximas` | Admisión | `https://localhost:62369/`, `00:00:05` y 32 conexiones. |
| `Logging:LogLevel` | Todos | Nivel de registro general, de ASP.NET Core y de EF Core. |
| `HttpsEnProxy` y `Kestrel:Endpoints:Http:Url` | Todos en Render | [Terminación HTTPS y puerto interno](#despliegue). |

La carga inicial crea las cuentas configuradas, la tarifa con cinco rangos, 32 capitales y el consecutivo de guías. La primera venta en una base nueva recibe la guía `1000001`. Los siguientes arranques conservan los datos existentes. Para cambiar la contraseña de una cuenta existente se necesita actualizar su credencial en la base, ya que la carga inicial solo crea las cuentas que falten.

### Sesión y permisos

| Cuenta de ejemplo | Rol | Permisos |
|---|---|---|
| `operador` | `Operador` | `envios.leer`, `ventas.leer`, `tarifas.leer`, `envios.registrar`, `tarifas.editar` |
| `consulta` | `Consulta` | `envios.leer`, `ventas.leer`, `tarifas.leer` |

Seguridad guarda el hash de cada contraseña. El navegador conserva el JWT en la cookie `__Host-sesion` con `Path=/`, `Secure`, `HttpOnly` y `SameSite=Strict`. Las solicitudes POST, PUT y DELETE con el navegador validan `Origin`, incluido el inicio de sesión. Los POST y PUT requieren `Content-Type: application/json`. Las API rechazan propiedades JSON desconocidas.

<a id="api"></a>

## Contrato HTTP

Las tres API utilizan Minimal APIs con Carter. Cada módulo registra sus rutas en `AddRoutes`. La columna de responsable identifica la clase que cumple el papel de controlador. Las respuestas de negocio son objetos o listas JSON directos. Los errores se expresan como `ProblemDetails` y pueden incluir `errors` por campo.

### Operaciones disponibles

Cada ruta enlaza con su ejemplo de uso. Despliega la operación para consultar el contrato completo y el comando de cURL.

Hay diez operaciones de negocio. Cada API también expone `/salud`. Los perfiles de desarrollo habilitan `/openapi.yaml` y `/swagger/index.html`. Admisión reutiliza la cotización de Tarifas al registrar una venta.

| Método | Ruta | Servicio y responsable | Función | Autorización | Entrada | Respuesta |
|---|---|---|---|---|---|---|
| `POST` | [`/api/v1/sesion`](#operacion-1) | Seguridad · `SesionEndpoints` | Valida el hash de la contraseña y entrega la cookie de sesión. | Pública | Usuario y clave | `200` Sesión |
| `GET` | [`/api/v1/sesion`](#operacion-2) | Seguridad · `SesionEndpoints` | Recupera usuario, vencimiento, rol y permisos. | Sesión válida | Sin cuerpo | `200` Sesión |
| `GET` | [`/api/v1/ciudades`](#operacion-3) | Admisión · `CiudadEndpoints` | Lista las ciudades por nombre. | Sesión con `envios.leer` | Sin cuerpo | `200` Ciudades |
| `GET` | [`/api/v1/tarifas/vigente`](#operacion-4) | Tarifas · `TarifaEndpoints` | Devuelve precios, límites, IVA y rangos de recargo. | Sesión con `tarifas.leer` | Sin cuerpo | `200` Tarifa |
| `PUT` | [`/api/v1/tarifas/vigente`](#actualizar-tarifa) | Tarifas · `TarifaEndpoints` | Publica una versión con todos los recargos. | Sesión con `tarifas.editar` | Tarifa e identificador de origen | `200` Tarifa vigente |
| `POST` | [`/api/v1/envios/cotizacion`](#operacion-5) | Tarifas · `EnvioEndpoints` | Calcula el precio sin registrar una guía. | Sesión con `tarifas.leer` | Paquete | `200` Cotización |
| `POST` | [`/api/v1/envios`](#operacion-6) | Admisión · `EnvioEndpoints` | Revalida el cobro y asigna una guía al registrar la venta. | Sesión con `envios.registrar` | Personas, paquete y total | `201` Envío |
| `GET` | [`/api/v1/envios/{numeroGuia}`](#operacion-7) | Admisión · `EnvioEndpoints` | Recupera los datos originales de la venta. | Sesión con `envios.leer` | Número en la ruta | `200` Envío |
| `GET` | [`/api/v1/reportes/ventas`](#operacion-8) | Admisión · `ReporteEndpoints` | Lista las ventas por número de guía descendente. | Sesión con `ventas.leer` | Página y tamaño | `200` Página de ventas |
| `DELETE` | [`/api/v1/sesion`](#operacion-9) | Seguridad · `SesionEndpoints` | Retira la cookie del navegador. | Sesión válida | Sin cuerpo | `204` Sin cuerpo |
| `GET` | [`/salud`](#operacion-10) | Seguridad · `Program.cs` | Comprobar salud | Pública | Sin cuerpo | `200` `text/plain` |
| `GET` | [`/salud`](#operacion-11) | Tarifas · `Program.cs` | Comprobar salud | Pública | Sin cuerpo | `200` `text/plain` |
| `GET` | [`/salud`](#operacion-12) | Admisión · `Program.cs` | Comprobar salud | Pública | Sin cuerpo | `200` `text/plain` |
| `GET` | [`/openapi.yaml`](#operacion-13) | Seguridad · `DocumentacionApi.cs` | Descargar el contrato | Pública en desarrollo | Sin cuerpo | `200` `application/yaml` |
| `GET` | [`/openapi.yaml`](#operacion-14) | Tarifas · `DocumentacionApi.cs` | Descargar el contrato | Pública en desarrollo | Sin cuerpo | `200` `application/yaml` |
| `GET` | [`/openapi.yaml`](#operacion-15) | Admisión · `DocumentacionApi.cs` | Descargar el contrato | Pública en desarrollo | Sin cuerpo | `200` `application/yaml` |
| `GET` | [`/swagger/index.html`](#operacion-16) | Seguridad · `DocumentacionApi.cs` | Abrir Swagger UI | Pública en desarrollo | Sin cuerpo | `200` `text/html` |
| `GET` | [`/swagger/index.html`](#operacion-17) | Tarifas · `DocumentacionApi.cs` | Abrir Swagger UI | Pública en desarrollo | Sin cuerpo | `200` `text/html` |
| `GET` | [`/swagger/index.html`](#operacion-18) | Admisión · `DocumentacionApi.cs` | Abrir Swagger UI | Pública en desarrollo | Sin cuerpo | `200` `text/html` |

### Ejemplos de solicitudes y respuestas

<details>
<summary><strong>Cómo ejecutar los ejemplos opcionales con cURL</strong></summary>

Con las API iniciadas desde Visual Studio, usa Bash o Git Bash y una versión de cURL que confíe en el certificado HTTPS de desarrollo. Desde la raíz del repositorio, introduce el valor de `Operador:Clave` del archivo privado de Seguridad.

```bash
umask 077
read -r -s -p 'Clave local de operador: ' CLAVE_OPERADOR
printf '\n'
```

Ejecuta las operaciones de negocio en orden, en la misma terminal. La primera guarda la cookie en `sesion.cookies`, archivo excluido de Git. Trátalo como una credencial. Los números de guía, fechas e importes son ilustrativos.

Si prefieres Postman, importa los [contratos por servicio](#arquitectura) y conserva las cookies entre llamadas. En POST, PUT y DELETE envía `Origin` con el origen HTTPS de la API que recibe la petición, incluido su puerto.

</details>

<a id="operacion-1"></a>
<details>
<summary><code>POST /api/v1/sesion</code> &nbsp; <strong>Iniciar sesión</strong></summary>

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
    "envios.registrar",
    "tarifas.editar"
  ]
}
```

**cURL**

```bash
CLAVE_JSON=${CLAVE_OPERADOR//\\/\\\\}
CLAVE_JSON=${CLAVE_JSON//\"/\\\"}
printf '{"usuario":"operador","clave":"%s"}' "$CLAVE_JSON" | \
  curl -sS -X POST "https://localhost:62347/api/v1/sesion" \
  -c sesion.cookies \
  -H "Origin: https://localhost:62347" \
  -H "Accept: application/json" \
  -H "Content-Type: application/json" \
  --data-binary @-
unset CLAVE_OPERADOR CLAVE_JSON
```

</details>

<a id="operacion-2"></a>
<details>
<summary><code>GET /api/v1/sesion</code> &nbsp; <strong>Consultar la sesión</strong></summary>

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
    "envios.registrar",
    "tarifas.editar"
  ]
}
```

**cURL**

```bash
curl -sS -X GET "https://localhost:62347/api/v1/sesion" \
  -b sesion.cookies \
  -H "Accept: application/json"
```

</details>

<a id="operacion-3"></a>
<details>
<summary><code>GET /api/v1/ciudades</code> &nbsp; <strong>Consultar ciudades</strong></summary>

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
curl -sS -X GET "https://localhost:62192/api/v1/ciudades" \
  -b sesion.cookies \
  -H "Accept: application/json"
```

</details>

<a id="operacion-4"></a>
<details>
<summary><code>GET /api/v1/tarifas/vigente</code> &nbsp; <strong>Consultar la tarifa vigente</strong></summary>

**`GET /api/v1/tarifas/vigente`** · Tarifas · [TarifaEndpoints](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/Endpoints/Tarifas/Tarifas/TarifaEndpoints.cs) · `ConsultarTarifaVigenteEndpoint.Manejar`

**Autorización** · Sesión con `tarifas.leer`.

Devuelve precios, límites, IVA y rangos de recargo. Cada rango excluye `desde` e incluye `hasta`. Las tasas son fracciones y el recargo se aplica al flete. Los valores siguientes corresponden a la tarifa inicial.

**Entrada** · Sin cuerpo ni parámetros.

**Respuesta `200 OK`**

```json
{
  "idTarifa": 1,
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
curl -sS -X GET "https://localhost:62369/api/v1/tarifas/vigente" \
  -b sesion.cookies \
  -H "Accept: application/json"
```

</details>

<a id="actualizar-tarifa"></a>
<details>
<summary><code>PUT /api/v1/tarifas/vigente</code> &nbsp; <strong>Actualizar la tarifa</strong></summary>

El operador envía el objeto completo del GET con el `idTarifa` que recibió. Los porcentajes viajan como fracciones. Los tramos cubren de cero a `valorMaximo` sin cruces ni vacíos. Se guarda una nueva versión con todos sus recargos en una sola transacción.

El servidor responde `200` con la nueva tarifa y su identificador. Las cotizaciones siguientes usan esa versión. Si otro operador publicó cambios durante la edición, el servidor responde `409`. Recarga la tarifa y revisa los valores antes de enviarlos otra vez. Un `403` indica que la cuenta carece del permiso `tarifas.editar` o que el origen no está permitido.

Para actualizar precios en local, guarda el JSON del GET anterior en `tarifa.json`, conserva el identificador y edita los importes que quieras cambiar.

```bash
curl -sS -X PUT "https://localhost:62369/api/v1/tarifas/vigente" \
  -H "Origin: https://localhost:62369" -H "Content-Type: application/json" \
  -b sesion.cookies --data-binary @tarifa.json
```

</details>

<a id="operacion-5"></a>
<details>
<summary><code>POST /api/v1/envios/cotizacion</code> &nbsp; <strong>Cotizar un envío</strong></summary>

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
curl -sS -X POST "https://localhost:62369/api/v1/envios/cotizacion" \
  -b sesion.cookies \
  -H "Origin: https://localhost:62369" \
  -H "Accept: application/json" \
  -H "Content-Type: application/json" \
  --data-binary '{"peso":4,"largo":0.4,"ancho":0.3,"alto":0.2,"valorDeclarado":80000}'
```

</details>

<a id="operacion-6"></a>
<details>
<summary><code>POST /api/v1/envios</code> &nbsp; <strong>Registrar un envío</strong></summary>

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
curl -sS -X POST "https://localhost:62192/api/v1/envios" \
  -b sesion.cookies \
  -H "Origin: https://localhost:62192" \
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

</details>

<a id="operacion-7"></a>
<details>
<summary><code>GET /api/v1/envios/{numeroGuia}</code> &nbsp; <strong>Consultar una guía</strong></summary>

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
curl -sS -X GET "https://localhost:62192/api/v1/envios/1000001" \
  -b sesion.cookies \
  -H "Accept: application/json"
```

</details>

<a id="operacion-8"></a>
<details>
<summary><code>GET /api/v1/reportes/ventas</code> &nbsp; <strong>Consultar ventas</strong></summary>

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
curl -sS -X GET "https://localhost:62192/api/v1/reportes/ventas?pagina=1&tamano=20" \
  -b sesion.cookies \
  -H "Accept: application/json"
```

</details>

<a id="operacion-9"></a>
<details>
<summary><code>DELETE /api/v1/sesion</code> &nbsp; <strong>Cerrar sesión</strong></summary>

**`DELETE /api/v1/sesion`** · Seguridad · [SesionEndpoints](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/Endpoints/Seguridad/Sesion/SesionEndpoints.cs) · `CerrarSesionEndpoint.Manejar`

**Autorización** · Sesión válida y encabezado `Origin` del navegador.

Retira la cookie del navegador. La respuesta caduca la cookie y cURL actualiza su archivo local. Una nueva consulta de sesión con ese archivo devuelve `401`.

**Entrada** · Sin cuerpo ni parámetros.

**Respuesta `204 No Content`** · Sin cuerpo ni JSON.

**cURL**

```bash
curl -sS -X DELETE "https://localhost:62347/api/v1/sesion" \
  -b sesion.cookies \
  -c sesion.cookies \
  -H "Origin: https://localhost:62347" \
  -o /dev/null -w "HTTP %{http_code}\n"
```

</details>

<a id="operacion-10"></a>
<details>
<summary><code>GET /salud</code> &nbsp; <strong>Comprobar salud en Seguridad</strong></summary>

**`GET /salud`** · [Seguridad · Program.cs](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/Program.cs) · Pública.

**Entrada** · Sin cuerpo ni parámetros. Perfil `DOTNET_Seguridad.Api` en HTTPS local.

**Respuesta** · `200 OK` con `Healthy` en texto plano. El registro de salud comprueba que la aplicación responde. No incluye una consulta a la base ni al resto de servicios.

```bash
curl -sS -X GET "https://localhost:62347/salud" -H "Accept: text/plain"
```

</details>

<a id="operacion-11"></a>
<details>
<summary><code>GET /salud</code> &nbsp; <strong>Comprobar salud en Tarifas</strong></summary>

**`GET /salud`** · [Tarifas · Program.cs](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/Program.cs) · Pública.

**Entrada** · Sin cuerpo ni parámetros. Perfil `DOTNET_Tarifas_Envios.Api` en HTTPS local.

**Respuesta** · `200 OK` con `Healthy` en texto plano. El registro de salud comprueba que la aplicación responde. No incluye una consulta a la base ni al resto de servicios.

```bash
curl -sS -X GET "https://localhost:62369/salud" -H "Accept: text/plain"
```

</details>

<a id="operacion-12"></a>
<details>
<summary><code>GET /salud</code> &nbsp; <strong>Comprobar salud en Admisión</strong></summary>

**`GET /salud`** · [Admisión · Program.cs](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/Program.cs) · Pública.

**Entrada** · Sin cuerpo ni parámetros. Perfil `DOTNET_Admision_Envios.Api` en HTTPS local.

**Respuesta** · `200 OK` con `Healthy` en texto plano. El registro de salud comprueba que la aplicación responde. No incluye una consulta a la base ni al resto de servicios.

```bash
curl -sS -X GET "https://localhost:62192/salud" -H "Accept: text/plain"
```

</details>

<a id="operacion-13"></a>
<details>
<summary><code>GET /openapi.yaml</code> &nbsp; <strong>Descargar el contrato en Seguridad</strong></summary>

**`GET /openapi.yaml`** · [Seguridad · DocumentacionApi.cs](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/Configuracion/DocumentacionApi.cs) · Pública en desarrollo.

**Entrada** · Sin cuerpo ni parámetros. Perfil `DOTNET_Seguridad.Api` en HTTPS local.

**Respuesta** · El cuerpo `200 OK` es el [YAML de Seguridad](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/wwwroot/openapi.yaml), que empieza con `openapi: 3.0.3`.

```bash
curl -sS -X GET "https://localhost:62347/openapi.yaml" -H "Accept: application/yaml"
```

</details>

<a id="operacion-14"></a>
<details>
<summary><code>GET /openapi.yaml</code> &nbsp; <strong>Descargar el contrato en Tarifas</strong></summary>

**`GET /openapi.yaml`** · [Tarifas · DocumentacionApi.cs](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/Configuracion/DocumentacionApi.cs) · Pública en desarrollo.

**Entrada** · Sin cuerpo ni parámetros. Perfil `DOTNET_Tarifas_Envios.Api` en HTTPS local.

**Respuesta** · El cuerpo `200 OK` es el [YAML de Tarifas](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/wwwroot/openapi.yaml), que empieza con `openapi: 3.0.3`.

```bash
curl -sS -X GET "https://localhost:62369/openapi.yaml" -H "Accept: application/yaml"
```

</details>

<a id="operacion-15"></a>
<details>
<summary><code>GET /openapi.yaml</code> &nbsp; <strong>Descargar el contrato en Admisión</strong></summary>

**`GET /openapi.yaml`** · [Admisión · DocumentacionApi.cs](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/Configuracion/DocumentacionApi.cs) · Pública en desarrollo.

**Entrada** · Sin cuerpo ni parámetros. Perfil `DOTNET_Admision_Envios.Api` en HTTPS local.

**Respuesta** · El cuerpo `200 OK` es el [YAML de Admisión](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/wwwroot/openapi.yaml), que empieza con `openapi: 3.0.3`.

```bash
curl -sS -X GET "https://localhost:62192/openapi.yaml" -H "Accept: application/yaml"
```

</details>

<a id="operacion-16"></a>
<details>
<summary><code>GET /swagger/index.html</code> &nbsp; <strong>Abrir Swagger UI en Seguridad</strong></summary>

**`GET /swagger/index.html`** · [Seguridad · DocumentacionApi.cs](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/Configuracion/DocumentacionApi.cs) · Pública en desarrollo.

**Entrada** · Sin cuerpo ni parámetros. Perfil `DOTNET_Seguridad.Api` en HTTPS local.

**Respuesta** · El cuerpo `200 OK` contiene la página HTML de Swagger UI. Abre [la interfaz de Seguridad](https://localhost:62347/swagger/index.html) para consultar el contrato del servicio.

```bash
curl -sS -X GET "https://localhost:62347/swagger/index.html" -H "Accept: text/html"
```

</details>

<a id="operacion-17"></a>
<details>
<summary><code>GET /swagger/index.html</code> &nbsp; <strong>Abrir Swagger UI en Tarifas</strong></summary>

**`GET /swagger/index.html`** · [Tarifas · DocumentacionApi.cs](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/Configuracion/DocumentacionApi.cs) · Pública en desarrollo.

**Entrada** · Sin cuerpo ni parámetros. Perfil `DOTNET_Tarifas_Envios.Api` en HTTPS local.

**Respuesta** · El cuerpo `200 OK` contiene la página HTML de Swagger UI. Abre [la interfaz de Tarifas](https://localhost:62369/swagger/index.html) para consultar el contrato del servicio.

```bash
curl -sS -X GET "https://localhost:62369/swagger/index.html" -H "Accept: text/html"
```

</details>

<a id="operacion-18"></a>
<details>
<summary><code>GET /swagger/index.html</code> &nbsp; <strong>Abrir Swagger UI en Admisión</strong></summary>

**`GET /swagger/index.html`** · [Admisión · DocumentacionApi.cs](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/Configuracion/DocumentacionApi.cs) · Pública en desarrollo.

**Entrada** · Sin cuerpo ni parámetros. Perfil `DOTNET_Admision_Envios.Api` en HTTPS local.

**Respuesta** · El cuerpo `200 OK` contiene la página HTML de Swagger UI. Abre [la interfaz de Admisión](https://localhost:62192/swagger/index.html) para consultar el contrato del servicio.

```bash
curl -sS -X GET "https://localhost:62192/swagger/index.html" -H "Accept: text/html"
```

</details>

<a id="pruebas"></a>
## Pruebas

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

Las pruebas de integración emplean servidores de prueba y sustituciones de dependencias. Los ejemplos cURL permiten verificar el recorrido completo con PostgreSQL y los tres servicios activos.

<a id="despliegue"></a>
## Despliegue en Render

Cada API se publica como un **Web Service** independiente. En Render, selecciona Docker, usa la carpeta del microservicio como raíz y contexto de compilación, y configura `/salud` como ruta de comprobación. Cada Dockerfile compila con `dotnet/sdk:10.0` y ejecuta la aplicación con `dotnet/aspnet:10.0`.

| Servicio y estado | Carpeta raíz | Definición | Secret Files |
|---|---|---|---|
| [Seguridad](https://posta-seguridad.onrender.com/salud) | `DOTNET_Seguridad_MS` | [Dockerfile](DOTNET_Seguridad_MS/Dockerfile) | `appsettings.Local.json`, `jwt.pub`, `jwt.key` |
| [Tarifas](https://posta-tarifas.onrender.com/salud) | `DOTNET_Tarifas_Envios_MS` | [Dockerfile](DOTNET_Tarifas_Envios_MS/Dockerfile) | `appsettings.Local.json`, `jwt.pub` |
| [Admisión](https://posta-admision.onrender.com/salud) | `DOTNET_Admision_Envios_MS` | [Dockerfile](DOTNET_Admision_Envios_MS/Dockerfile) | `appsettings.Local.json`, `jwt.pub` |

Cada contenedor recibe `--ArchivoPrivado /etc/secrets/appsettings.Local.json`. En **Secret Files**, carga el JSON **completo** de ese servicio y las claves de producción. Usa dos conexiones a PostgreSQL con los permisos de su esquema y ajusta los valores siguientes.

| Propiedad | Valor en el despliegue de Posta |
|---|---|
| `OrigenPermitido` | `https://angular-admision-envios.vercel.app` |
| `HttpsEnProxy` | `true`. Render termina HTTPS y se comunica con Kestrel por HTTP. |
| `Kestrel:Endpoints:Http:Url` | `http://0.0.0.0:10000` |
| `Jwt:ClavePublica` | `/etc/secrets/jwt.pub` en las tres API |
| `Jwt:ClavePrivada` | `/etc/secrets/jwt.key` solo en Seguridad |
| `Tarifas:Url` | `https://posta-tarifas.onrender.com/` en Admisión |
| `Tarifas:TiempoEspera` | `00:01:30` en Admisión para permitir hasta 90 segundos de espera |

En el JSON, cada segmento separado por `:` corresponde a un nivel de anidación. Por ejemplo, estas propiedades se agregan en la raíz del archivo de cada API.

```json
{
  "HttpsEnProxy": true,
  "Kestrel": {
    "Endpoints": {
      "Http": { "Url": "http://0.0.0.0:10000" }
    }
  }
}
```

El [cliente de Vercel](https://angular-admision-envios.vercel.app) distribuye las peticiones mediante [sus reglas de reescritura](https://github.com/JorgeQ12/Angular_Admision_Envios/blob/main/vercel.json). Para otra instalación, actualiza el origen permitido, la URL de Tarifas y los destinos de esas reglas. Comprueba que los tres enlaces de estado devuelvan `Healthy` y verifica una sesión y una cotización desde el cliente. Tras un periodo de inactividad, la primera respuesta puede tardar.

<a id="dependencias"></a>

## Dependencias y librerías clave

<details>
<summary>Ver paquetes, versiones y uso en cada proyecto</summary>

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

</details>

<a id="diagnostico"></a>
## Diagnóstico

| Síntoma | Qué revisar |
|---|---|
| Falta un archivo al iniciar | Comprueba el nombre y la ubicación de `appsettings.Local.json` y las rutas PEM del servicio. En Render revisa sus Secret Files. |
| Falla una migración o una consulta | Comprueba las dos cadenas, la conectividad y los [permisos del esquema](#configuracion). Revisa la salida de Visual Studio o los registros de Render. |
| El navegador o cURL rechazan el certificado | Confía en el certificado de desarrollo de ASP.NET Core y verifica que el cliente utilice el almacén de certificados correspondiente. |
| `400` o `415` | Revisa el JSON, los tipos y el encabezado de contenido. Para la cotización interna envía una única credencial. |
| `401` | Repite el inicio de sesión y conserva la cookie. Comprueba el vencimiento del token y que las claves RSA correspondan al mismo par. |
| `403` | Revisa el permiso requerido y la coincidencia de `Origin` con `OrigenPermitido`. La cuenta de consulta carece del permiso de registro. |
| `404` al reimprimir | Usa el número recibido en la respuesta `201` o consulta el reporte. |
| `409` al confirmar | Muestra el nuevo precio y solicita aceptación antes de reenviar la venta. |
| `422` | Comprueba el volumen y el valor declarado contra la tarifa vigente. Los máximos iniciales son 1,2 m³ y $1.500.000. |
| `503` durante el registro | Comprueba la salud de Tarifas, su certificado, `Tarifas:Url` y `Tarifas:TiempoEspera`. Las guías anteriores se pueden consultar sin volver a cotizar. |

## Contacto y soporte

Registra incidencias en [GitHub Issues de posta-backend](https://github.com/JorgeQ12/posta-backend/issues). Incluye el servicio, el entorno, la ruta, el estado HTTP, pasos reproducibles y registros depurados. Retira los datos personales, cookies, tokens y contraseñas antes de adjuntar información.
