# Posta · API de envíos

Tres microservicios en .NET 10 y PostgreSQL 17.

| Servicio | Función | Puerto HTTPS local |
|---|---|---|
| [Seguridad](DOTNET_Seguridad_MS) | Inicio, consulta y cierre de sesión | 62347 |
| [Tarifas](DOTNET_Tarifas_Envios_MS) | Consulta de tarifas y cotización del paquete | 62369 |
| [Admisión](DOTNET_Admision_Envios_MS) | Registro de envíos, guías y reporte de ventas | 62192 |

## Ejecución local

Desde la raíz, con Docker Compose, PowerShell y OpenSSL disponibles, ejecuta lo siguiente.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Entorno\Preparar.ps1
docker compose up -d --build
```

Abre [Swagger](https://localhost:7443/swagger/index.html). El certificado de desarrollo está firmado por `.local/ca.crt`. Inicia sesión en `POST /api/v1/sesion` como `operador` o `consulta` con la clave correspondiente de `.env`.

Para usar Visual Studio, ejecuta `Entorno/PrepararVisualStudio.ps1`, inicia PostgreSQL con `docker compose up -d --wait postgres` y abre la solución de cada servicio. Las pruebas se ejecutan con `dotnet test` desde la carpeta de cada solución.

## Render

Ejecuta `Entorno/Render/PrepararClaves.ps1` y abre el [Blueprint de Render](https://render.com/deploy?repo=https://github.com/JorgeQ12/posta-backend). Configura `JWT_PRIVADA_B64` y `JWT_PUBLICA_B64` con los archivos correspondientes de `.local/render`. Asigna a `OrigenPermitido` el origen HTTPS exacto del [frontend](https://github.com/JorgeQ12/Angular_Admision_Envios), sin barra final.

El frontend debe servir `/api/v1/sesion` desde Seguridad, `/api/v1/tarifas/vigente` y `/api/v1/envios/cotizacion` desde Tarifas, y las demás rutas de `/api/v1/` desde Admisión. Comprueba `/salud` en cada servicio.
