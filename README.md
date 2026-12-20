# Posta · Backend de admisión de envíos

[Frontend en Angular](https://github.com/JorgeQ12/Angular_Admision_Envios) · [Preparar el despliegue en Render](https://render.com/deploy?repo=https://github.com/JorgeQ12/posta-backend)

Tres API en .NET 10 permiten iniciar sesión, cotizar un paquete y registrar una venta. La guía conserva las direcciones y el cobro aceptado para poder reimprimirla junto con la factura, incluso si las tarifas cambian.

| Servicio | Responsabilidad | Esquema en PostgreSQL |
|---|---|---|
| [Seguridad](DOTNET_Seguridad_MS/DOTNET_Seguridad_MS.slnx) | Autenticar a las personas que operan el sistema y administrar la sesión. | `seguridad` |
| [Tarifas](DOTNET_Tarifas_Envios_MS/DOTNET_Tarifas_Envios_MS.slnx) | Validar el paquete y calcular flete, recargo e IVA con los parámetros vigentes. | `tarifas` |
| [Admisión](DOTNET_Admision_Envios_MS/DOTNET_Admision_Envios_MS.slnx) | Registrar el envío, asignar el número de guía y consultar ventas. | `admision` |

## Ejecución local con Docker

Se necesitan Docker Compose, PowerShell y OpenSSL. En Windows también sirve el OpenSSL incluido en Git. Ejecuta estos comandos desde la raíz del repositorio.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Entorno\Preparar.ps1
docker compose up -d --build
docker compose ps
```

Abre [Swagger](https://localhost:7443/swagger/index.html) para consultar el [contrato de las nueve operaciones](Documentacion/Api.openapi.yaml). El certificado local lo firma la autoridad de desarrollo de `.local/ca.crt`. El script genera las claves y los certificados locales sin instalarlos en el equipo.

1. Busca `CLAVE_OPERADOR` en el archivo local `.env` y usa ese valor con el usuario `operador` en `POST /api/v1/sesion`. El navegador envía la cookie en las siguientes peticiones.
2. Usa el ejemplo de `POST /api/v1/envios/cotizacion`. Revisa el total y envíalo como `totalAceptado` en `POST /api/v1/envios`. Si la tarifa cambió, el servicio responde `409` con la nueva cotización para pedir una segunda aceptación.
3. Consulta `GET /api/v1/reportes/ventas?pagina=1&tamano=20`. Con el número de guía puedes recuperar el detalle en `GET /api/v1/envios/{numeroGuia}`.
4. Para probar los permisos de solo lectura, cierra la sesión y entra como `consulta` con `CLAVE_CONSULTA`. Esta cuenta puede cotizar e imprimir documentos. El registro de ventas requiere el permiso `envios.registrar`.

`docker compose down` detiene el entorno sin borrar el volumen de PostgreSQL. Las migraciones y los datos iniciales se aplican durante el arranque. Los registros que ya existen conservan sus valores.

## Ejecución en Visual Studio

Para ejecutar las soluciones por separado instala el SDK de .NET 10 y las herramientas de desarrollo web. Usa PostgreSQL local en Docker y abre las soluciones de la tabla inicial.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Entorno\PrepararVisualStudio.ps1
docker compose up -d --wait postgres
dotnet dev-certs https --check --trust
```

El [script para Visual Studio](Entorno/PrepararVisualStudio.ps1) configura las conexiones y las credenciales en los secretos de usuario de .NET. Cada solución tiene su propio perfil HTTPS. Los puertos locales son `62347` para Seguridad, `62369` para Tarifas y `62192` para Admisión. Para confirmar ventas deben estar disponibles las tres API.

## Organización del código

Cada servicio divide las responsabilidades entre el dominio, la aplicación y los adaptadores. Las reglas de negocio se prueban sin iniciar la API. Carter organiza los endpoints, MediatR coordina los casos de uso y Ardalis.Specification describe los filtros de consulta. Persistencia implementa los repositorios genéricos de lectura y escritura sobre EF Core y la unidad de trabajo.

El navegador recibe un JWT en una cookie `HttpOnly` y `Secure`. Cada API comprueba la firma, la vigencia y los permisos. Admisión obtiene la cotización definitiva por HTTPS con el token del operador. Si Tarifas falla, la venta se detiene antes de asignar una guía. Al consultar documentos anteriores se utiliza el valor histórico guardado en Admisión.

## Pruebas

```powershell
dotnet test .\DOTNET_Seguridad_MS\DOTNET_Seguridad_MS.slnx
dotnet test .\DOTNET_Tarifas_Envios_MS\DOTNET_Tarifas_Envios_MS.slnx
dotnet test .\DOTNET_Admision_Envios_MS\DOTNET_Admision_Envios_MS.slnx
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Entorno\VerificarCapas.ps1
```

## Despliegue

El [Blueprint de Render](render.yaml) define tres servicios web Docker y una instancia PostgreSQL. La [guía de despliegue](Entorno/Render/README.md) explica las claves, la publicación bajo un solo origen HTTPS, las comprobaciones de salud y los límites del plan gratuito.
