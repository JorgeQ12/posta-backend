# Publicar las tres API en Render

El [Blueprint](../../render.yaml) despliega `posta-seguridad`, `posta-tarifas` y `posta-admision` como servicios web independientes con Docker. Los tres usan la instancia PostgreSQL 17 `posta-datos` dentro de la misma región. El acceso externo a la base queda deshabilitado.

## 1. Preparar el dominio y las claves

Define el origen HTTPS definitivo del frontend, sin ruta ni barra final. Si se usa Vercel, se necesita el dominio estable de producción. Las URL temporales de vista previa cambian en cada entrega.

Genera un par de claves exclusivo para este entorno en la raíz del repositorio. El [script](PrepararClaves.ps1) utiliza OpenSSL, conserva las claves existentes y crea dos archivos de texto en `.local/render`. Protege el contenido privado aunque esté codificado en Base64.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Entorno\Render\PrepararClaves.ps1
```

## 2. Crear los recursos

En [Render](https://dashboard.render.com/) elige **New → Blueprint**, conecta el repositorio y selecciona `render.yaml` en la raíz. Antes de aplicar, revisa que se crearán tres servicios y una base de datos, todos en el plan `free`. Elige un espacio sin recursos previos con esos nombres. Si ya existe una instancia gratuita de PostgreSQL, hace falta elegir otro espacio disponible o revisar el plan antes de continuar.

El [asistente de Blueprints](https://render.com/docs/infrastructure-as-code) solicita estas variables en Seguridad.

| Variable | Valor |
|---|---|
| `OrigenPermitido` | Origen HTTPS de la aplicación, por ejemplo `https://mi-aplicacion.vercel.app`. |
| `JWT_PRIVADA_B64` | Contenido de `.local/render/JWT_PRIVADA_B64.txt`, disponible solo en Seguridad. |
| `JWT_PUBLICA_B64` | Contenido de `.local/render/JWT_PUBLICA_B64.txt`, compartido con Admisión y Tarifas. |

Render genera las contraseñas de las cuentas `operador` y `consulta` en `Operador__Clave` y `Consulta__Clave`. Consúltalas en **Environment** de Seguridad. Guarda las credenciales en un gestor de secretos. La creación inicial conserva los usuarios existentes, por lo que editar el valor de la variable después de crearlos no cambia su contraseña almacenada.

## 3. Conectar el navegador

Copia las URL HTTPS asignadas por Render. El sitio de Angular debe redirigir internamente las solicitudes con estas reglas de proxy, preservando el método, la ruta, el origen del navegador y las cabeceras `Cookie` y `Set-Cookie`. El orden permite distinguir cotización de registro.

| Ruta del frontend | Destino |
|---|---|
| `/api/v1/sesion` | Seguridad |
| `/api/v1/tarifas/vigente` | Tarifas |
| `/api/v1/envios/cotizacion` | Tarifas |
| Resto de `/api/v1/*` | Admisión |

El navegador accede siempre al dominio del frontend. La cookie `__Host-sesion` se asocia a ese dominio. Las peticiones con cambios de estado exigen que `Origin` coincida exactamente con `OrigenPermitido`. La URL de Tarifas usada por Admisión se obtiene de Render para la llamada HTTPS del servidor.

## 4. Comprobar el despliegue

Abre `/salud` en cada URL asignada. Cada instancia debe devolver `200` cuando la aplicación haya completado las migraciones y pueda atender peticiones. Después realiza una venta desde el dominio del frontend y consulta el documento desde Ventas. La ruta de salud confirma que responde el proceso. La prueba de venta también comprueba las conexiones y los permisos.

El [arranque](iniciar.sh) de Seguridad aplica el [script de esquemas](../Inicializar.sql) con la credencial administrativa de PostgreSQL. Admisión y Tarifas esperan sus propios roles. Cada API ejecuta sus migraciones con su rol de escritura y usa una conexión separada para consultas. Si fallan los permisos, revisa primero los registros de Seguridad. Las claves de los roles creados se conservan al reiniciar.

## Límites del entorno gratuito

Según las [condiciones de Render](https://render.com/docs/free), cada servicio gratuito se suspende tras 15 minutos sin tráfico. El primer acceso puede tardar alrededor de un minuto. Los tres comparten la cuota mensual del espacio. El PostgreSQL gratuito caduca a los 30 días, dispone de 1 GB y carece de copias de seguridad administradas. Usa datos de demostración y planifica la conservación de los registros antes del vencimiento.
