<h1 align="center">Posta · Admisión de envíos</h1>
<p align="center"><strong>Backend de Posta · Seguridad, Tarifas y Admisión</strong></p>
<p align="center">
  <a href="https://github.com/JorgeQ12/posta-frontend"><img alt="Angular 22" src="https://img.shields.io/badge/Angular-22-DD0031"></a>
  <a href="https://dotnet.microsoft.com/"><img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4"></a>
  <a href="#arquitectura"><img alt="Arquitectura hexagonal" src="https://img.shields.io/badge/Arquitectura-Hexagonal-166534"></a>
  <a href="https://www.postgresql.org/"><img alt="PostgreSQL 17" src="https://img.shields.io/badge/PostgreSQL-17-336791"></a>
</p>
<p align="center">
  <a href="#inicio">Inicio rápido</a> &nbsp;·&nbsp; <a href="#arquitectura">Arquitectura</a> &nbsp;·&nbsp; <a href="#secuencias">Secuencias</a> &nbsp;·&nbsp; <a href="#api">Contrato HTTP</a> &nbsp;·&nbsp; <a href="#pruebas">Pruebas</a> &nbsp;·&nbsp; <a href="#despliegue">Despliegue</a>
</p>

Posta cotiza paquetes, registra ventas y conserva los datos originales de cada guía. El backend separa la sesión, las tarifas y la admisión en tres microservicios de .NET 10. El [cliente Angular](https://github.com/JorgeQ12/posta-frontend) permite consultar las ventas, imprimir los documentos y publicar cambios de tarifa.

| Para empezar | Dónde ir |
|---|---|
| Abrir la aplicación | [Posta en AWS](https://d3efh9jvu0i9n4.cloudfront.net/ingreso) · [Posta en Vercel](https://posta-envios.vercel.app) · [Inicio local con Visual Studio](#inicio) |
| Comprobar los servicios en Render | [Seguridad](https://posta-seguridad.onrender.com/salud) · [Tarifas](https://posta-tarifas.onrender.com/salud) · [Admisión](https://posta-admision.onrender.com/salud) |
| Entender una venta o un cambio de precio | [Diagramas de secuencia](#secuencias) · [Ejemplos HTTP](#api) |
| Revisar la implementación | [Estructura del repositorio](#estructura) · [Frontend Angular](https://github.com/JorgeQ12/posta-frontend) |

[Configuración](#configuracion) · [Dependencias](#dependencias) · [Diagnóstico](#diagnostico) · [Documentación](#documentacion)

<a id="inicio"></a>
## Inicio rápido

### 1. Preparar las tres API

Usa Visual Studio con las herramientas de ASP.NET y el SDK de .NET 10. Prepara una base PostgreSQL, los usuarios de [lectura y escritura](#configuracion) y un par de claves RSA en formato PEM para desarrollo. Las API se conectan con EF Core 10 y Npgsql.

| Servicio | Solución | Plantilla | Perfil y puertos HTTP / HTTPS |
|---|---|---|---|
| Seguridad | [DOTNET_Seguridad_MS.slnx](DOTNET_Seguridad_MS/DOTNET_Seguridad_MS.slnx) | [appsettings.example.json](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/appsettings.example.json) | [DOTNET_Seguridad.Api](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/Properties/launchSettings.json) · `62348` / [62347](https://localhost:62347/swagger/index.html) |
| Tarifas | [DOTNET_Tarifas_Envios_MS.slnx](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios_MS.slnx) | [appsettings.example.json](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/appsettings.example.json) | [DOTNET_Tarifas_Envios.Api](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/Properties/launchSettings.json) · `62370` / [62369](https://localhost:62369/swagger/index.html) |
| Admisión | [DOTNET_Admision_Envios_MS.slnx](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios_MS.slnx) | [appsettings.example.json](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/appsettings.example.json) | [DOTNET_Admision_Envios.Api](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/Properties/launchSettings.json) · `62193` / [62192](https://localhost:62192/swagger/index.html) |

1. Dentro de cada proyecto `.Api`, copia su plantilla como **`appsettings.Local.json`** en la misma carpeta. Completa `ConnectionStrings:Lectura` y `ConnectionStrings:Escritura` con los datos de [tu base y sus permisos](#configuracion).
2. Usa la misma clave pública en los tres servicios y la privada solo en Seguridad. Las plantillas esperan `.local/jwt.pub` y `.local/jwt.key` en la raíz del repositorio. Si están en otra ubicación, cambia las rutas en cada archivo privado.
3. En Seguridad, configura las dos cuentas de prueba en `appsettings.Local.json` antes de iniciar la API por primera vez.

#### Cuentas de demostración local

Para reproducir las pruebas con una base local nueva, completa las secciones `Operador` y `Consulta` con estos valores. Son ejemplos públicos exclusivos para desarrollo.

| Sección | Usuario | Clave | Acceso |
|---|---|---|---|
| `Operador` | `operador` | `PostaLocal!Operador7` | Cotizar, consultar clientes, registrar ventas, reimprimir y modificar tarifas. |
| `Consulta` | `consulta` | `PostaLocal!Consulta7` | Cotizar, consultar el historial y reimprimir. |

La carga inicial crea las cuentas que faltan y guarda el hash de cada clave. Si la cuenta ya existe, conserva su contraseña. En Render utiliza credenciales privadas diferentes.

> [!IMPORTANT]
> Cada API incluye `appsettings.json`, `appsettings.Development.json` y la plantilla `appsettings.example.json`. Guarda las credenciales en `appsettings.Local.json`. [`.gitignore`](.gitignore) excluye ese archivo, las claves, la carpeta `.local/` y los archivos `*.cookies`.

### 2. Iniciar con Visual Studio

Abre la solución del servicio, selecciona el perfil del proyecto `.Api` y pulsa **F5**. Acepta el certificado HTTPS de desarrollo si Visual Studio lo solicita. El perfil usa `--environment Development --ArchivoPrivado appsettings.Local.json` y abre Swagger. Con `BaseDatos:Inicializar` en `true`, cada API aplica sus migraciones pendientes y agrega los datos iniciales que falten.

Puedes depurar cada servicio por separado. Para registrar una venta, abre las tres soluciones en instancias distintas de Visual Studio y deja las tres API en ejecución.

<details>
<summary>Inicio opcional desde la terminal con los mismos perfiles</summary>

Desde la raíz del backend, ejecuta cada comando en una terminal distinta. Los perfiles cargan el archivo privado de su proyecto y configuran los puertos de la tabla anterior.

```powershell
dotnet run --project DOTNET_Seguridad_MS/DOTNET_Seguridad.Api --launch-profile DOTNET_Seguridad.Api
dotnet run --project DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api --launch-profile DOTNET_Tarifas_Envios.Api
dotnet run --project DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api --launch-profile DOTNET_Admision_Envios.Api
```

</details>

### 3. Probar una venta

Usa las tres pestañas de Swagger en **el mismo navegador**, siempre con `https://localhost`. La cookie segura se comparte entre los puertos del mismo host.

1. En [Seguridad](https://localhost:62347/swagger/index.html), inicia sesión con `POST /api/v1/sesion` y la cuenta `operador`.
2. En [Tarifas](https://localhost:62369/swagger/index.html), [cotiza el paquete](#operacion-5) con `POST /api/v1/envios/cotizacion` y conserva el total.
3. En [Admisión](https://localhost:62192/swagger/index.html), consulta las ciudades y [busca a cada persona por su documento](#operacion-cliente). Si es su primer envío, completa sus datos. Registra la venta con `POST /api/v1/envios` usando el total en `totalAceptado` y recupera la guía con `GET /api/v1/envios/{numeroGuia}`.
4. Cierra la sesión en Seguridad con `DELETE /api/v1/sesion`.

Para usar la interfaz, sigue el [inicio local de Angular](https://github.com/JorgeQ12/posta-frontend#inicio-local). Su [proxy local](https://github.com/JorgeQ12/posta-frontend/blob/main/proxy.conf.mjs) dirige las solicitudes de `https://localhost:4200` a los puertos HTTPS de Visual Studio y adapta el encabezado `Origin` al de cada API.

<a id="arquitectura"></a>
## Arquitectura

| Servicio | Responsabilidad | Solución | Contrato |
|---|---|---|---|
| Seguridad | Autentica al usuario, emite la cookie y permite consultar y cerrar la sesión. | [DOTNET_Seguridad_MS](DOTNET_Seguridad_MS/DOTNET_Seguridad_MS.slnx) | [YAML](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/wwwroot/openapi.yaml) |
| Tarifas | Publica versiones de la tarifa, valida el paquete y calcula el cobro vigente. | [DOTNET_Tarifas_Envios_MS](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios_MS.slnx) | [YAML](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/wwwroot/openapi.yaml) |
| Admisión | Consulta ciudades y clientes, valida el importe con Tarifas, registra la guía y entrega el reporte. | [DOTNET_Admision_Envios_MS](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios_MS.slnx) | [YAML](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/wwwroot/openapi.yaml) |

### Comunicación entre servicios

```mermaid
graph TD
    C["Angular"] -->|HTTPS| W["Servidor local de Angular o Vercel"]
    W -->|Sesión| S["Seguridad"]
    W -->|Tarifa y cotización| T["Tarifas"]
    W -->|Ciudades, clientes, envíos y ventas| A["Admisión"]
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
2. Tarifas consulta la versión vigente al cotizar. Calcula el flete según el peso, aplica el recargo según el valor declarado y suma el IVA. Cotizar no consume un número de guía.
3. El operador ingresa el tipo y número de documento de cada persona. Admisión devuelve los datos de su última guía para que el operador confirme la dirección y el teléfono. Si la persona es nueva, puede completar el formulario manualmente.
4. Al confirmar, Admisión vuelve a consultar el precio **antes** de abrir la transacción. Si coincide con `totalAceptado`, registra el historial de las personas, el consecutivo, la guía y el cobro en una transacción serializable.
5. Las reimpresiones usan los datos guardados al confirmar la venta. Los cambios posteriores de dirección o tarifa conservan el historial de las guías emitidas.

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
    loop Remitente y destinatario
        C->>A: GET /api/v1/clientes con tipo y número de documento
        A->>BD: Consultar la última guía del cliente
        BD-->>A: Datos de la persona si existe
        A-->>C: 200 · Datos para revisar o 404 · Completar a mano
    end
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
        alt La venta se confirma
            BD-->>A: Transacción confirmada
            A-->>C: 201 · Envío con número de guía
        else Persiste un conflicto de escritura
            BD-->>A: Transacción revertida
            A-->>C: 409 · Revisar el reporte de ventas
        end
    end
```

### Cómo entra en vigor una tarifa

El operador edita la versión que obtuvo con el [GET de la tarifa](#operacion-4). El [PUT](#actualizar-tarifa) comprueba el identificador dentro de la transacción. Si dos operadores parten de la misma versión, el segundo debe revisar lo que publicó el primero.

```mermaid
sequenceDiagram
    autonumber
    participant C as Angular
    participant T as Tarifas
    participant BD as PostgreSQL
    C->>T: GET /api/v1/tarifas/vigente
    T->>BD: Consultar la versión más reciente y sus recargos
    T-->>C: 200 · Tarifa con idTarifa
    C->>T: PUT /api/v1/tarifas/vigente con la versión consultada
    T->>BD: Iniciar transacción serializable y comprobar idTarifa
    alt Versión vigente y escritura confirmada
        T->>BD: Insertar tarifa y recargos de la nueva versión
        BD-->>T: Nuevo identificador
        T-->>C: 200 · Nueva tarifa
        C->>T: POST /api/v1/envios/cotizacion
        T->>BD: Leer la versión recién publicada
        T-->>C: 200 · Desglose y total actualizado
    else Versión anterior o conflicto al guardar
        T-->>C: 409 · Volver a consultar y revisar los cambios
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
## Estructura del repositorio

El árbol incluye las tres soluciones del backend, sus proyectos de pruebas y los archivos de la raíz. Se excluyen la configuración privada, las cachés y los resultados de compilación. Los [documentos de diseño](#documentacion) y el [cliente Angular](https://github.com/JorgeQ12/posta-frontend) se consultan por separado.

<details>
<summary>Ver el árbol completo de posta-backend</summary>

```text
posta-backend/
├── .github/
│   └── workflows/
│       └── produccion.yml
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
│   │   │       ├── Clientes/
│   │   │       │   ├── Consultas/
│   │   │       │   │   └── ConsultarClienteEndpoint.cs
│   │   │       │   └── ClienteEndpoints.cs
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
│   │   ├── Peticiones/
│   │   │   ├── Ciudad.http
│   │   │   ├── Cliente.http
│   │   │   ├── Envio.http
│   │   │   └── Reporte.http
│   │   ├── Properties/
│   │   │   └── launchSettings.json
│   │   ├── Respuestas/
│   │   │   └── ExtensionesResultado.cs
│   │   ├── Seguridad/
│   │   │   ├── IUsuarioActual.cs
│   │   │   ├── Permisos.cs
│   │   │   ├── SeguridadApi.cs
│   │   │   └── UsuarioActual.cs
│   │   ├── wwwroot/
│   │   │   └── openapi.yaml
│   │   ├── appsettings.Development.json
│   │   ├── appsettings.example.json
│   │   ├── appsettings.json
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
│   │   │       │   ├── Clientes/
│   │   │       │   │   └── Consultas/
│   │   │       │   │       └── ConsultarCliente/
│   │   │       │   │           ├── Errores/
│   │   │       │   │           │   └── ErroresConsultaCliente.cs
│   │   │       │   │           ├── ConsultarClienteConsulta.cs
│   │   │       │   │           ├── ConsultarClienteManejador.cs
│   │   │       │   │           ├── ConsultarClienteRespuesta.cs
│   │   │       │   │           └── ConsultarClienteValidador.cs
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
│   │   │           │   ├── HistorialPorDatos.cs
│   │   │           │   └── UltimosDatosDelCliente.cs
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
│   │   │   ├── 20261221002000_NumeroGuiaComoTexto.cs
│   │   │   ├── 20261221002000_NumeroGuiaComoTexto.Designer.cs
│   │   │   └── ContextoEscrituraModelSnapshot.cs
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
│   │   │   │   ├── FlujoAdmisionPruebas.cs
│   │   │   │   ├── PermisosHttpPruebas.cs
│   │   │   │   ├── RegistrarEnvioHttpPruebas.cs
│   │   │   │   └── ServidorAdmision.cs
│   │   │   ├── Persistencia/
│   │   │   │   ├── ModeloPostgresPruebas.cs
│   │   │   │   ├── SeparacionRepositoriosPruebas.cs
│   │   │   │   └── UnidadDeTrabajoPruebas.cs
│   │   │   ├── Tarifas/
│   │   │   │   └── ClienteTarifasPruebas.cs
│   │   │   └── DOTNET_Admision_Envios.Pruebas.Integracion.csproj
│   │   └── DOTNET_Admision_Envios.Pruebas.Unitarias/
│   │       ├── Admision/
│   │       │   ├── ClientePruebas.cs
│   │       │   ├── ConsultasPruebas.cs
│   │       │   ├── RegistrarEnvioPruebas.cs
│   │       │   └── ValidacionPruebas.cs
│   │       ├── Api/
│   │       │   ├── ConfiguracionApi.cs
│   │       │   ├── EndpointsPruebas.cs
│   │       │   └── MiddlewarePruebas.cs
│   │       ├── Persistencia/
│   │       │   ├── DatosInicialesPruebas.cs
│   │       │   ├── ModeloPruebas.cs
│   │       │   └── UnidadDeTrabajoPruebas.cs
│   │       ├── Tarifas/
│   │       │   └── ClienteTarifasPruebas.cs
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
│   │   ├── Peticiones/
│   │   │   └── Sesion.http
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
│   │   ├── appsettings.example.json
│   │   ├── appsettings.json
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
│   │   │       │       │   │   └── CerrarSesionManejador.cs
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
│   │   │   └── OpcionesCuenta.cs
│   │   ├── Repositorios/
│   │   │   ├── RepositorioEscritura.cs
│   │   │   └── RepositorioLectura.cs
│   │   ├── DOTNET_Seguridad.Persistencia.csproj
│   │   └── RegistroDependencias.cs
│   ├── Pruebas/
│   │   ├── DOTNET_Seguridad.Pruebas.Integracion/
│   │   │   ├── ApiSeguridad.cs
│   │   │   ├── ConfiguracionPruebas.cs
│   │   │   ├── DOTNET_Seguridad.Pruebas.Integracion.csproj
│   │   │   ├── PersistenciaPruebas.cs
│   │   │   └── SesionPruebas.cs
│   │   └── DOTNET_Seguridad.Pruebas.Unitarias/
│   │       ├── Autenticacion.cs
│   │       ├── CargaInicial.cs
│   │       ├── CasosDeSesion.cs
│   │       ├── DOTNET_Seguridad.Pruebas.Unitarias.csproj
│   │       ├── EndpointsDeSesion.cs
│   │       ├── PersistenciaDeUsuarios.cs
│   │       ├── ProteccionHttp.cs
│   │       ├── SesionDeNavegador.cs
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
│   │   │           ├── Comandos/
│   │   │           │   └── ActualizarTarifaVigenteEndpoint.cs
│   │   │           ├── Consultas/
│   │   │           │   └── ConsultarTarifaVigenteEndpoint.cs
│   │   │           └── TarifaEndpoints.cs
│   │   ├── Errores/
│   │   │   ├── ManejadorExcepciones.cs
│   │   │   └── ManejoErrores.cs
│   │   ├── Peticiones/
│   │   │   ├── Envio.http
│   │   │   └── Tarifa.http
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
│   │   ├── appsettings.example.json
│   │   ├── appsettings.json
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
│   │   │       │       ├── Comandos/
│   │   │       │       │   └── ActualizarTarifaVigente/
│   │   │       │       │       ├── ActualizarTarifaVigenteComando.cs
│   │   │       │       │       ├── ActualizarTarifaVigenteManejador.cs
│   │   │       │       │       └── ActualizarTarifaVigenteValidador.cs
│   │   │       │       └── Consultas/
│   │   │       │           └── ConsultarTarifaVigente/
│   │   │       │               ├── ConsultarTarifaVigenteConsulta.cs
│   │   │       │               └── ConsultarTarifaVigenteManejador.cs
│   │   │       ├── Comunes/
│   │   │       │   └── Dtos/
│   │   │       │       ├── IdentificadorRecargoDto.cs
│   │   │       │       ├── RecargoDto.cs
│   │   │       │       └── TarifaVigenteDto.cs
│   │   │       └── Especificaciones/
│   │   │           └── Tarifas/
│   │   │               ├── IdTarifaVigenteEspecificacion.cs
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
│   │   ├── Repositorios/
│   │   │   ├── RepositorioEscritura.cs
│   │   │   └── RepositorioLectura.cs
│   │   ├── DOTNET_Tarifas_Envios.Persistencia.csproj
│   │   └── RegistroDependencias.cs
│   ├── Pruebas/
│   │   ├── DOTNET_Tarifas_Envios.Pruebas.Integracion/
│   │   │   ├── ApiTarifasPruebas.cs
│   │   │   ├── ConfiguracionTarifasPruebas.cs
│   │   │   ├── DOTNET_Tarifas_Envios.Pruebas.Integracion.csproj
│   │   │   ├── PersistenciaTarifasPruebas.cs
│   │   │   └── ServidorTarifas.cs
│   │   └── DOTNET_Tarifas_Envios.Pruebas.Unitarias/
│   │       ├── CasosDeUsoPruebas.cs
│   │       ├── DOTNET_Tarifas_Envios.Pruebas.Unitarias.csproj
│   │       ├── EdicionTarifaPruebas.cs
│   │       ├── EndpointsPruebas.cs
│   │       ├── PersistenciaPruebas.cs
│   │       ├── SeguridadApiPruebas.cs
│   │       └── TarifaPruebas.cs
│   ├── .dockerignore
│   ├── Dockerfile
│   └── DOTNET_Tarifas_Envios_MS.slnx
├── .gitattributes
├── .gitignore
├── cobertura.runsettings
└── README.md
```

</details>

<a id="configuracion"></a>
## Configuración y base de datos

### Conexiones y permisos

Las plantillas apuntan a PostgreSQL en `127.0.0.1:5432` y usan la base `admision_envios`. Crea la base y sus usuarios antes de iniciar las API. Ajusta los datos de conexión a tu instalación. Los tres servicios pueden compartir la base porque cada uno administra sus tablas y migraciones en su propio esquema.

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
    "Lectura": "Host=127.0.0.1;Port=5432;Database=admision_envios;GSS Encryption Mode=Disable;Username=lectura_admision;Password=TU_CLAVE_LOCAL",
    "Escritura": "Host=127.0.0.1;Port=5432;Database=admision_envios;GSS Encryption Mode=Disable;Username=app_admision;Password=TU_CLAVE_LOCAL"
  }
}
```

### Configuración de cada servicio

En Visual Studio, expande `appsettings.json` dentro de cada proyecto `.Api`. Los archivos están en la misma carpeta. Al arrancar, los valores del último archivo cargado tienen prioridad.

| Archivo | Uso |
| --- | --- |
| `appsettings.json` | Configuración común. Es el único JSON de configuración que se incluye en la imagen de Docker. |
| `appsettings.Development.json` | Direcciones de desarrollo y opciones locales de HTTPS. Se carga con el perfil de Visual Studio. |
| `appsettings.Local.json` | Configuración privada. El perfil la carga al final con `--ArchivoPrivado` desde la carpeta del proyecto. Render usa su propio archivo privado. |
| `appsettings.example.json` | Plantilla completa para crear el archivo privado. La aplicación no la carga al arrancar. |

Reinicia el servicio después de modificar el archivo privado.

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

Al iniciar por primera vez, Seguridad crea las cuentas configuradas, Tarifas carga la versión `1` con cinco rangos y Admisión registra 32 capitales y el consecutivo `GUIA`. La primera venta recibe el número `1000001`. La inicialización conserva los datos existentes. Cambiar `Clave` en el archivo privado no reemplaza la contraseña de una cuenta ya creada.

La API entrega `numeroGuia` como texto. Si ya hay ventas, la [migración de Admisión](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Persistencia/Migraciones/20261221002000_NumeroGuiaComoTexto.cs) convierte la guía y la referencia de su cobro a `varchar(19)` en la misma transacción. El consecutivo sigue siendo numérico y conserva su último valor.

### Sesión y permisos

| Cuenta de ejemplo | Rol | Permisos |
|---|---|---|
| `operador` | `Operador` | `envios.leer`, `ventas.leer`, `tarifas.leer`, `envios.registrar`, `tarifas.editar` |
| `consulta` | `Consulta` | `envios.leer`, `ventas.leer`, `tarifas.leer` |

Seguridad guarda el hash de cada contraseña. El navegador conserva el JWT en la cookie `__Host-sesion` con `Path=/`, `Secure`, `HttpOnly` y `SameSite=Strict`. Las solicitudes POST, PUT y DELETE con el navegador validan `Origin`, incluido el inicio de sesión. Los POST y PUT requieren `Content-Type: application/json`. Las API rechazan propiedades JSON desconocidas.

<a id="api"></a>

## Contrato HTTP

Las tres API usan Minimal APIs con Carter. Cada módulo registra sus rutas en `AddRoutes`. Las respuestas de negocio devuelven objetos o listas JSON. Los errores de validación pueden incluir `errors` por campo y los conflictos de negocio se detallan en `ProblemDetails`.

### Operaciones disponibles

Cada ruta enlaza con su ejemplo de uso. Despliega la operación para consultar el contrato completo y el comando de cURL.

El contrato incluye once operaciones de negocio y nueve rutas de servicio. Cada API expone `/salud` y, en desarrollo, `/openapi.yaml` y `/swagger/index.html`. Admisión reutiliza la cotización de Tarifas al registrar una venta.

| Método | Ruta | Servicio y responsable | Función | Autorización | Entrada | Respuesta |
|---|---|---|---|---|---|---|
| `POST` | [`/api/v1/sesion`](#operacion-1) | Seguridad · `SesionEndpoints` | Valida el hash de la contraseña y entrega la cookie de sesión. | Pública | Usuario y clave | `200` Sesión |
| `GET` | [`/api/v1/sesion`](#operacion-2) | Seguridad · `SesionEndpoints` | Recupera usuario, vencimiento, rol y permisos. | Sesión válida | Sin cuerpo | `200` Sesión |
| `GET` | [`/api/v1/ciudades`](#operacion-3) | Admisión · `CiudadEndpoints` | Lista las ciudades por nombre. | Sesión con `envios.leer` | Sin cuerpo | `200` Ciudades |
| `GET` | [`/api/v1/clientes`](#operacion-cliente) | Admisión · `ClienteEndpoints` | Recupera los últimos datos del cliente. | Sesión con `envios.registrar` | Tipo y número de documento | `200` Cliente o `404` |
| `GET` | [`/api/v1/tarifas/vigente`](#operacion-4) | Tarifas · `TarifaEndpoints` | Devuelve la versión, los precios, los límites, el IVA y los recargos. | Sesión con `tarifas.leer` | Sin cuerpo | `200` Tarifa |
| `PUT` | [`/api/v1/tarifas/vigente`](#actualizar-tarifa) | Tarifas · `TarifaEndpoints` | Publica una versión con todos los recargos. | Sesión con `tarifas.editar` | Tarifa e identificador de origen | `200` Tarifa vigente o `409` por edición simultánea |
| `POST` | [`/api/v1/envios/cotizacion`](#operacion-5) | Tarifas · `EnvioEndpoints` | Calcula el precio sin registrar una guía. | Sesión con `tarifas.leer` | Paquete | `200` Cotización |
| `POST` | [`/api/v1/envios`](#operacion-6) | Admisión · `EnvioEndpoints` | Revalida el cobro y asigna una guía al registrar la venta. | Sesión con `envios.registrar` | Personas, paquete y total | `201` Envío o `409` por cambio de precio o venta simultánea |
| `GET` | [`/api/v1/envios/{numeroGuia}`](#operacion-7) | Admisión · `EnvioEndpoints` | Recupera los datos originales de la venta. | Sesión con `envios.leer` | Guía en la ruta (`string`) | `200` Envío |
| `GET` | [`/api/v1/reportes/ventas`](#operacion-8) | Admisión · `ReporteEndpoints` | Lista las ventas por número de guía descendente. | Sesión con `ventas.leer` | Página, tamaño y prefijo de guía opcional | `200` Página de ventas |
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

Ejecuta los comandos en la misma terminal. El inicio de sesión guarda la cookie en `sesion.cookies`, archivo excluido de Git. Trátalo como una credencial. Los ejemplos de venta parten de la tarifa inicial. Deja el [PUT opcional](#actualizar-tarifa) para después de consultar la primera guía y antes de cerrar sesión. Los números de guía, fechas e importes son ilustrativos.

Si prefieres Postman, importa los [contratos por servicio](#arquitectura) y conserva las cookies entre llamadas. En POST, PUT y DELETE envía `Origin` con el origen HTTPS de la API que recibe la petición, incluido su puerto.

</details>

<a id="operacion-1"></a>
<details>
<summary><code>POST /api/v1/sesion</code> &nbsp; <strong>Iniciar sesión</strong></summary>

**`POST /api/v1/sesion`** · Seguridad · [SesionEndpoints](DOTNET_Seguridad_MS/DOTNET_Seguridad.Api/Endpoints/Seguridad/Sesion/SesionEndpoints.cs) · `IniciarSesionEndpoint.Manejar`

**Autorización** · Acceso público con encabezado `Origin` del navegador.

El ejemplo usa la [cuenta de demostración local](#cuentas-de-demostración-local). Si configuraste otra contraseña, usa la de tu base local. El ejemplo de cURL lee la clave desde la terminal. Si las credenciales son incorrectas, la API devuelve `401`. Al ingresar, el cuerpo devuelve los datos de la sesión y el encabezado `Set-Cookie` lleva el JWT en una cookie HttpOnly. Para probar las rutas protegidas en Swagger, inicia sesión en Seguridad y abre las demás API con el mismo navegador y host.

**Entrada**

```json
{
  "usuario": "operador",
  "clave": "PostaLocal!Operador7"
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

<a id="operacion-cliente"></a>
<details>
<summary><code>GET /api/v1/clientes</code> &nbsp; <strong>Consultar un cliente por documento</strong></summary>

**`GET /api/v1/clientes`** · Admisión · [ClienteEndpoints](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/Endpoints/Admision/Clientes/ClienteEndpoints.cs) · `ConsultarClienteEndpoint.Manejar`

**Autorización** · Sesión con `envios.registrar`.

**Entrada** · Los parámetros `tipoDocumento` y `documento` son obligatorios. Conserva los ceros iniciales. La consulta toma la guía de mayor número donde aparece el cliente. Si figura en ambos roles en esa guía, devuelve los datos del remitente.

**cURL**

```bash
curl -sS -X GET "https://localhost:62192/api/v1/clientes?tipoDocumento=CC&documento=1000000001" \
  -b sesion.cookies \
  -H "Accept: application/json"
```

**Respuesta `200 OK`** tras [registrar el envío](#operacion-6).

```json
{
  "tipoDocumento": "CC",
  "documento": "1000000001",
  "primerNombre": "Ana",
  "primerApellido": "Díaz",
  "telefono": "3000000001",
  "idCiudad": "11001",
  "nombreCiudad": "Bogotá",
  "direccion": "Calle 10 # 15-20"
}
```

Un `400` indica un documento inválido. Si no hay ventas previas, el servicio responde `404` y el operador completa los campos. El cliente se guarda al confirmar el envío.

</details>

<a id="operacion-4"></a>
<details>
<summary><code>GET /api/v1/tarifas/vigente</code> &nbsp; <strong>Consultar la tarifa vigente</strong></summary>

**`GET /api/v1/tarifas/vigente`** · Tarifas · [TarifaEndpoints](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/Endpoints/Tarifas/Tarifas/TarifaEndpoints.cs) · `ConsultarTarifaVigenteEndpoint.Manejar`

**Autorización** · Sesión con `tarifas.leer`.

El campo `idTarifa` identifica la versión vigente. Consérvalo para [publicar cambios](#actualizar-tarifa). Cada rango excluye `desde` e incluye `hasta`. Las tasas son fracciones y el recargo se aplica al flete. Los valores siguientes corresponden a la tarifa inicial.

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
<summary><code>PUT /api/v1/tarifas/vigente</code> &nbsp; <strong>Publicar una nueva tarifa</strong></summary>

**`PUT /api/v1/tarifas/vigente`** · Tarifas · [TarifaEndpoints](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/Endpoints/Tarifas/Tarifas/TarifaEndpoints.cs) · `ActualizarTarifaVigenteEndpoint.Manejar`

**Autorización** · Sesión con `tarifas.editar` y encabezado `Origin` del navegador.

Envía la tarifa completa que recibiste en el [GET](#operacion-4), incluido su `idTarifa`. Modifica los valores que necesites. Tarifas comprueba la versión y guarda la nueva tarifa con sus recargos en una sola transacción. Cada cotización posterior consulta la versión vigente.

**Entrada** · En este ejemplo la tarifa consultada tiene `idTarifa: 1`. Solo cambia el precio base, de $45.000 a $50.000. El IVA y las tasas van de 0 a 1. Los rangos deben cubrir desde cero hasta `valorMaximo` sin vacíos ni cruces.

```json
{
  "idTarifa": 1,
  "precioBase": 50000,
  "kilosBase": 5,
  "precioKiloExtra": 2000,
  "volumenMaximo": 1.2,
  "valorMaximo": 1500000,
  "porcentajeIva": 0.19,
  "recargos": [
    {"desde": 0, "hasta": 100000, "tasa": 0.01},
    {"desde": 100000, "hasta": 500000, "tasa": 0.015},
    {"desde": 500000, "hasta": 750000, "tasa": 0.025},
    {"desde": 750000, "hasta": 1000000, "tasa": 0.03},
    {"desde": 1000000, "hasta": 1500000, "tasa": 0.04}
  ]
}
```

**Respuesta `200 OK`** · El servidor asigna el nuevo identificador. Conserva el que recibas en la respuesta.

```json
{
  "idTarifa": 2,
  "precioBase": 50000,
  "kilosBase": 5,
  "precioKiloExtra": 2000,
  "volumenMaximo": 1.2,
  "valorMaximo": 1500000,
  "porcentajeIva": 0.19,
  "recargos": [
    {"desde": 0, "hasta": 100000, "tasa": 0.01},
    {"desde": 100000, "hasta": 500000, "tasa": 0.015},
    {"desde": 500000, "hasta": 750000, "tasa": 0.025},
    {"desde": 750000, "hasta": 1000000, "tasa": 0.03},
    {"desde": 1000000, "hasta": 1500000, "tasa": 0.04}
  ]
}
```

**cURL** · El comando modifica los precios de la base local. Úsalo solo si la tarifa vigente corresponde al ejemplo. Si ya tiene otra versión, consulta sus valores y revisa qué quieres modificar antes de enviar el cuerpo completo.

```bash
curl -sS -X PUT "https://localhost:62369/api/v1/tarifas/vigente" \
  -b sesion.cookies \
  -H "Origin: https://localhost:62369" \
  -H "Accept: application/json" \
  -H "Content-Type: application/json" \
  --data-binary '{"idTarifa":1,"precioBase":50000,"kilosBase":5,"precioKiloExtra":2000,"volumenMaximo":1.2,"valorMaximo":1500000,"porcentajeIva":0.19,"recargos":[{"desde":0,"hasta":100000,"tasa":0.01},{"desde":100000,"hasta":500000,"tasa":0.015},{"desde":500000,"hasta":750000,"tasa":0.025},{"desde":750000,"hasta":1000000,"tasa":0.03},{"desde":1000000,"hasta":1500000,"tasa":0.04}]}'
```

**Respuesta `409 Conflict`** · Otro operador guardó una versión más reciente o hubo un conflicto de escritura. Vuelve a consultar la tarifa, compara los valores y confirma los cambios antes de reintentarlo.

```json
{
  "title": "La tarifa cambió",
  "status": 409,
  "detail": "Consulta la tarifa vigente y revisa los cambios antes de guardar de nuevo."
}
```

Un `400` indica datos inválidos, como rangos incompletos o un identificador ausente. Un `403` indica falta del permiso `tarifas.editar` o un origen no permitido.

</details>

<a id="operacion-5"></a>
<details>
<summary><code>POST /api/v1/envios/cotizacion</code> &nbsp; <strong>Cotizar un envío</strong></summary>

**`POST /api/v1/envios/cotizacion`** · Tarifas · [EnvioEndpoints](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Api/Endpoints/Tarifas/Envios/EnvioEndpoints.cs) · `CotizarEnvioEndpoint.Manejar`

**Autorización** · Sesión con `tarifas.leer` y encabezado `Origin` del navegador.

Calcula el precio sin registrar una guía. Expresa el peso en kilogramos, las dimensiones en metros y `valorDeclarado` en pesos colombianos enteros. Todos deben ser positivos. El servicio devuelve `400` por valores inválidos y `422` si se supera el volumen o el valor permitido. Esta ruta también acepta el JWT del operador mediante `Authorization: Bearer` cuando Admisión cotiza sin cookie. Mezclar ambas credenciales produce `400`.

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

Admisión obtiene el operador de la sesión y vuelve a cotizar antes de asignar una guía. Envía el importe que aceptó el cliente en `totalAceptado`. Cada solicitud que termine en `201` crea una venta.

- Los tipos `CC` y `NIT` exigen dígitos. `CE` y `Pasaporte` admiten también letras de la A a la Z.
- Envía cada nombre y apellido por separado, solo con letras. Puedes omitir `segundoNombre` y `segundoApellido` cuando no correspondan.
- Usa texto numérico para el teléfono y los códigos del [catálogo de ciudades](#operacion-3). El paquete conserva las unidades de la [cotización](#operacion-5).
- La dirección de cada persona admite hasta 150 caracteres. Debe contener al menos una letra o un dígito.
- Envía el peso, las tres dimensiones y el valor declarado como números JSON en ambas operaciones. Un número entre comillas o un cálculo fuera del rango decimal devuelve `400`. Si el paquete supera un tope de la tarifa, recibes `422`.
- Admisión compara el total aceptado con el nuevo total. El cuerpo de registro no incluye `idTarifa`.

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
  "numeroGuia": "1000001",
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

**Respuesta `409 Conflict` con `cotizacion`** · El total cambió. Admisión conserva el consecutivo. Muestra el nuevo desglose y vuelve a enviar la solicitud con el nuevo `totalAceptado` solo cuando el cliente lo confirme. Este ejemplo corresponde al [cambio del precio base a $50.000](#actualizar-tarifa).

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

**Respuesta `409 Conflict` sin `cotizacion`** · Otra venta entró en conflicto con la escritura. Revisa el [reporte de ventas](#operacion-8) antes de intentar registrar el envío de nuevo.

```json
{
  "title": "Venta sin confirmar",
  "status": 409,
  "detail": "Otra venta se registró al mismo tiempo. Revisa el reporte de ventas antes de volver a confirmar."
}
```

Si el paquete excede los límites vigentes, Admisión devuelve `422`. Si no puede confirmar el precio con Tarifas, devuelve `503`.

</details>

<a id="operacion-7"></a>
<details>
<summary><code>GET /api/v1/envios/{numeroGuia}</code> &nbsp; <strong>Consultar una guía</strong></summary>

**`GET /api/v1/envios/{numeroGuia}`** · Admisión · [EnvioEndpoints](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios.Api/Endpoints/Admision/Envios/EnvioEndpoints.cs) · `ConsultarEnvioEndpoint.Manejar`

**Autorización** · Sesión con `envios.leer`.

Recupera los datos originales de la venta. Permite volver a imprimir la guía y la factura del remitente sin recalcular la tarifa. Si la guía no existe, devuelve `404`.

**Entrada** · Usa el `numeroGuia` que devuelve el registro. Es una cadena de dígitos entre `1000001` y `9223372036854775807`, sin ceros iniciales. Conserva ese texto al construir la ruta. La petición no lleva cuerpo.

**Respuesta `200 OK`**

```json
{
  "numeroGuia": "1000001",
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

**Entrada** · Los parámetros `pagina` y `tamano` son enteros positivos y sus valores predeterminados son 1 y 20. Para ver las guías que empiezan por 100, usa `?pagina=1&tamano=20&prefijoGuia=100`. Omite `prefijoGuia` para listar todas las ventas. El prefijo admite entre 3 y 19 dígitos, sin ceros iniciales y hasta el máximo del consecutivo, `9223372036854775807`.

**Respuesta `200 OK`**

```json
{
  "pagina": 1,
  "tamano": 20,
  "totalRegistros": 1,
  "ventas": [
    {
      "numeroGuia": "1000001",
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
curl -sS -X GET "https://localhost:62192/api/v1/reportes/ventas?pagina=1&tamano=20&prefijoGuia=100" \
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

### Solo pruebas unitarias con cobertura

Desde la raíz del backend, con el SDK de .NET y las dependencias disponibles, ejecuta los proyectos de xUnit directamente.

```powershell
dotnet test DOTNET_Admision_Envios_MS/Pruebas/DOTNET_Admision_Envios.Pruebas.Unitarias/DOTNET_Admision_Envios.Pruebas.Unitarias.csproj --settings cobertura.runsettings --collect "XPlat Code Coverage"
dotnet test DOTNET_Seguridad_MS/Pruebas/DOTNET_Seguridad.Pruebas.Unitarias/DOTNET_Seguridad.Pruebas.Unitarias.csproj --settings cobertura.runsettings --collect "XPlat Code Coverage"
dotnet test DOTNET_Tarifas_Envios_MS/Pruebas/DOTNET_Tarifas_Envios.Pruebas.Unitarias/DOTNET_Tarifas_Envios.Pruebas.Unitarias.csproj --settings cobertura.runsettings --collect "XPlat Code Coverage"
```

[Coverlet](cobertura.runsettings) escribe `coverage.json` y `coverage.cobertura.xml` en una subcarpeta de `TestResults` en cada proyecto. La medición incluye los ensamblados de producción de Posta, los mapeos y las migraciones de persistencia. Excluye pruebas y bibliotecas de terceros. Para obtener el porcentaje de líneas del backend, divide la suma de `lines-covered` por la suma de `lines-valid` de los tres XML de la misma ejecución y multiplica por 100.

Los proyectos unitarios referencian la API para invocar delegados y comprobar respuestas, permisos y errores con contextos en memoria. Los casos de persistencia examinan metadatos, operaciones de esquema y colaboradores simulados. Estas pruebas se ejecutan sin iniciar servidores ni abrir conexiones a una base de datos.

### Suites completas con integración

Cada solución incluye pruebas unitarias y de integración con xUnit. Desde la raíz, ejecuta los tres comandos para cubrir las seis suites.

```powershell
dotnet test DOTNET_Seguridad_MS/DOTNET_Seguridad_MS.slnx -c Release
dotnet test DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios_MS.slnx -c Release
dotnet test DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios_MS.slnx -c Release
```

| Solución | Cobertura de las pruebas incluidas |
|---|---|
| Seguridad | Credenciales, origen y formato de la petición, vigencia de la sesión, permisos y persistencia de cuentas. |
| Tarifas | Cálculo del flete, límites de peso y volumen, rangos de recargo y actualización de la tarifa vigente. |
| Admisión | Registro y consulta de guías, historial de clientes, paginación, cambios de precio, permisos y reintentos de transacción. |

Las seis suites se ejecutan sin levantar las API ni configurar una base externa. Admisión usa SQLite en memoria para probar sus repositorios y transacciones con los manejadores reales. Las comprobaciones del modelo de PostgreSQL y la separación de conexiones se mantienen por separado. Seguridad y Tarifas usan el proveedor en memoria de EF Core. Para verificar el recorrido completo con PostgreSQL y los tres servicios activos, sigue los ejemplos cURL.

### Verificar un cambio de tarifa

Usa una base local de prueba con la tarifa inicial y una sesión de operador. El ejemplo sigue el paquete de 4 kg y $80.000 de valor declarado de la [cotización](#operacion-5).

1. Cotiza y [registra una venta](#operacion-6) con el total de $54.085,50. Guarda el número de guía.
2. [Consulta la tarifa](#operacion-4) y conserva la respuesta original. [Publica una nueva versión](#actualizar-tarifa) con el mismo `idTarifa` de la consulta y `precioBase` en `50000`.
3. Vuelve a cotizar el paquete. El flete pasa a $50.000, el recargo a $500 y el IVA a $9.595. El total esperado es **$60.095**.
4. Si intentas registrar otra venta con el total anterior, Admisión devuelve `409` con el nuevo desglose. [Consulta la guía anterior](#operacion-7) para comprobar que su cobro sigue en $54.085,50.
5. Si reenvías la edición con el identificador anterior, Tarifas devuelve `409`. Para restablecer el precio, consulta la versión vigente y publica otra con `precioBase` en `45000`, conservando los demás valores.

La tarifa vigente es la de mayor `idTarifa`. El [dominio de Tarifas](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios.Dominio/Modulos/Tarifas/Modelos/Tarifas/Tarifa.cs) calcula el peso excedente de forma proporcional y redondea el flete, el recargo y el IVA a dos decimales.

<a id="despliegue"></a>
## Despliegue

### Producción en AWS

En cada push a `main`, [GitHub Actions](.github/workflows/produccion.yml) identifica los microservicios que cambiaron. Para cada uno empaqueta su carpeta y la revisión del commit, obtiene acceso temporal con OpenID Connect e inicia una ejecución de `posta-backend` en CodePipeline. CodeBuild publica la imagen en ECR con el identificador del commit. ECS actualiza únicamente el servicio seleccionado.

| Carpeta | Variable `Servicio` | Servicio en ECS |
|---|---|---|
| `DOTNET_Seguridad_MS` | `seguridad` | `posta-seguridad` |
| `DOTNET_Tarifas_Envios_MS` | `tarifas` | `posta-tarifas` |
| `DOTNET_Admision_Envios_MS` | `admision` | `posta-admision` |

Los cambios limitados a `Pruebas/`, documentación, soluciones, perfiles de inicio local o configuración de cobertura omiten la publicación. Si el mismo push modifica código de otra API, solo se despliega esa API. Los contratos OpenAPI que se sirven desde `wwwroot` forman parte de la aplicación. Para repetir una entrega desde `main`, abre **Actions → Desplegar Posta en AWS → Run workflow** y elige un servicio o todos.

### Despliegue en Render

Cada API se publica como un **Web Service** independiente. En Render, selecciona Docker, usa la carpeta del microservicio como raíz y contexto de compilación, y configura `/salud` como ruta de comprobación. Cada Dockerfile compila con `dotnet/sdk:10.0` y ejecuta la aplicación con `dotnet/aspnet:10.0`.

| Servicio y estado | Carpeta raíz | Definición | Secret Files |
|---|---|---|---|
| [Seguridad](https://posta-seguridad.onrender.com/salud) | `DOTNET_Seguridad_MS` | [Dockerfile](DOTNET_Seguridad_MS/Dockerfile) | `appsettings.Local.json`, `jwt.pub`, `jwt.key` |
| [Tarifas](https://posta-tarifas.onrender.com/salud) | `DOTNET_Tarifas_Envios_MS` | [Dockerfile](DOTNET_Tarifas_Envios_MS/Dockerfile) | `appsettings.Local.json`, `jwt.pub` |
| [Admisión](https://posta-admision.onrender.com/salud) | `DOTNET_Admision_Envios_MS` | [Dockerfile](DOTNET_Admision_Envios_MS/Dockerfile) | `appsettings.Local.json`, `jwt.pub` |

Cada contenedor recibe `--ArchivoPrivado /etc/secrets/appsettings.Local.json`. En **Secret Files**, carga el JSON **completo** de ese servicio y las claves de producción. Usa dos conexiones a PostgreSQL con los permisos de su esquema y ajusta los valores siguientes.

| Propiedad | Valor en el despliegue de Posta |
|---|---|
| `OrigenPermitido` | `https://posta-envios.vercel.app` |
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

El [cliente de Vercel](https://posta-envios.vercel.app) distribuye las peticiones mediante [sus reglas de reescritura](https://github.com/JorgeQ12/posta-frontend/blob/main/vercel.json). Para otra instalación, actualiza el origen permitido, la URL de Tarifas y los destinos de esas reglas. Comprueba que los tres enlaces de estado devuelvan `Healthy` y verifica una sesión y una cotización desde el cliente. Tras un periodo de inactividad, la primera respuesta puede tardar.

<a id="dependencias"></a>

## Dependencias y librerías clave

<details>
<summary>Ver paquetes, versiones y uso en cada proyecto</summary>

Esta tabla recoge las referencias directas de los 20 proyectos de .NET. Las siglas **A**, **S** y **T** identifican Admisión, Seguridad y Tarifas. **P.** corresponde a los proyectos de pruebas. Cada versión declarada ocupa una fila. El proyecto de integración de Admisión también referencia el marco compartido `Microsoft.AspNetCore.App` de .NET 10.

| Paquete NuGet | Versión declarada | Proyectos | Uso |
|---|---|---|---|
| `Ardalis.Specification.EntityFrameworkCore` | `9.3.1` | Persistencia (todas) | Aplica las especificaciones a consultas de EF Core. |
| `Ardalis.Specification` | `9.3.1` | Aplicacion (A, T) · Dominio (todas) | Define filtros, órdenes y proyecciones para los repositorios. |
| `Carter` | `10.0.0` | Api (todas) | Organiza las rutas de Minimal APIs en módulos `ICarterModule`. |
| `coverlet.collector` | `10.1.1` | P. Unitarias (todas) | Recoge cobertura con VSTest y genera informes JSON y Cobertura XML. |
| `FluentValidation.DependencyInjectionExtensions` | `12.1.1` | Aplicacion (todas) | Registra los validadores de cada caso de uso por inyección de dependencias. |
| `FluentValidation` | `12.1.1` | Aplicacion (T) | Expresa las reglas de validación de las consultas de Tarifas. |
| `MediatR` | `12.5.0` | Aplicacion (todas) | Despacha comandos y consultas a sus manejadores. |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | `10.0.8` | Api (todas) | Valida el JWT y crea la identidad usada por las políticas de acceso. |
| `Microsoft.AspNetCore.Mvc.Testing` | `10.0.8` | P. Integración (todas) | Levanta el servidor de prueba con `WebApplicationFactory`. |
| `Microsoft.Bcl.Cryptography` | `10.0.16` | Autenticacion (S) | Proporciona soporte criptográfico de .NET para las operaciones de firma. |
| `Microsoft.EntityFrameworkCore.Design` | `10.0.8` | Api (todas) · Persistencia (A, T) | Herramientas de diseño y migraciones de EF Core. |
| `Microsoft.EntityFrameworkCore.InMemory` | `10.0.8` | P. Integración (S, T) | Sustituye los contextos de base de datos en las pruebas de integración. |
| `Microsoft.EntityFrameworkCore.Sqlite` | `10.0.8` | P. Integración (A) | Ejecuta las consultas y transacciones de Admisión en una base relacional en memoria. |
| `Microsoft.EntityFrameworkCore.Relational` | `10.0.8` | Persistencia (todas) | Proporciona migraciones, transacciones y mapeos relacionales. |
| `Microsoft.EntityFrameworkCore` | `10.0.8` | Persistencia (A, T) | Proporciona los contextos, el seguimiento de entidades y la persistencia. |
| `Microsoft.Extensions.Configuration.Abstractions` | `10.0.8` | Persistencia (A) | Permite leer la configuración de persistencia sin acoplarla a su origen. |
| `Microsoft.Extensions.Configuration.Binder` | `10.0.16` | Autenticacion (S) | Enlaza las opciones de emisión y firma del JWT. |
| `Microsoft.Extensions.Configuration.Binder` | `10.0.8` | Persistencia (S) | Enlaza la configuración de cuentas de carga inicial. |
| `Microsoft.Extensions.Identity.Core` | `10.0.16` | Autenticacion (S) | Genera y verifica los hashes de las contraseñas con `PasswordHasher`. |
| `Microsoft.IdentityModel.JsonWebTokens` | `8.25.0` | Autenticacion (S) | Crea los tokens con credenciales de firma y claims del usuario. |
| `Microsoft.NET.Test.Sdk` | `17.11.1` | P. Integración (todas) · P. Unitarias (todas) | Ejecuta las suites mediante la plataforma de pruebas de .NET. |
| `Moq` | `4.20.72` | P. Unitarias (todas) | Simula las dependencias de cada servicio en las pruebas unitarias. |
| `SQLitePCLRaw.bundle_e_sqlite3` | `3.0.5` | P. Integración (A) | Aporta el motor SQLite que usan las pruebas de Admisión. |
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
| `409` al editar una tarifa | [Consulta la versión vigente](#operacion-4) y revisa los cambios antes de volver a publicar. |
| `409` al registrar una venta | Si la respuesta incluye `cotizacion`, pide al cliente que confirme el nuevo total. Si falta ese campo, revisa el reporte de ventas antes de reintentar. |
| `422` | Comprueba el volumen y el valor declarado contra la tarifa vigente. Los máximos iniciales son 1,2 m³ y $1.500.000. |
| `503` durante el registro | Comprueba la salud de Tarifas, su certificado, `Tarifas:Url` y `Tarifas:TiempoEspera`. Las guías anteriores se pueden consultar sin volver a cotizar. |

<a id="documentacion"></a>
## Documentación

Consulta los contratos de cada API en [Swagger](#inicio) y las [opciones de despliegue](#despliegue).

## Contacto y soporte

Registra incidencias en [GitHub Issues de posta-backend](https://github.com/JorgeQ12/posta-backend/issues). Incluye el servicio, el entorno, la ruta, el estado HTTP, pasos reproducibles y registros depurados. Retira los datos personales, cookies, tokens y contraseñas antes de adjuntar información.
