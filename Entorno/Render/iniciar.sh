#!/usr/bin/env bash
set -euo pipefail
umask 077

# Render termina TLS en su proxy. Kestrel escucha en el puerto interno asignado.
export ASPNETCORE_HTTP_PORTS="${PORT:-10000}"
export PGSSLMODE=require PGCONNECT_TIMEOUT=5 PGGSSENCMODE=disable
export Jwt__ClavePublica=/tmp/jwt.pub
printf '%s' "${JWT_PUBLICA_B64:?}" | base64 -d > "$Jwt__ClavePublica"

case "$PROYECTO" in
  DOTNET_Seguridad)
    esquema=seguridad
    export Jwt__ClavePrivada=/tmp/jwt.key
    printf '%s' "${JWT_PRIVADA_B64:?}" | base64 -d > "$Jwt__ClavePrivada"
    # Solo el inicializador recibe la credencial administradora de la base.
    psql -X --no-password -q -v render=1 -f Inicializar.sql
    unset PGUSER PGPASSWORD JWT_PRIVADA_B64
    unset CLAVE_ADMISION CLAVE_TARIFAS CLAVE_LECTURA_ADMISION CLAVE_LECTURA_TARIFAS
    ;;
  DOTNET_Admision_Envios) esquema=admision ;;
  DOTNET_Tarifas_Envios) esquema=tarifas ;;
  *) echo 'Servicio desconocido' >&2; exit 1 ;;
esac

# El primer despliegue puede arrancar Tarifas o Admisión antes que Seguridad.
escritura="CLAVE_${esquema^^}"
lectura="CLAVE_LECTURA_${esquema^^}"
for intento in {1..60}; do
  if PGUSER="app_$esquema" PGPASSWORD="${!escritura}" psql -X -w -qc 'SELECT 1' &>/dev/null; then
    break
  fi
  if (( intento == 60 )); then
    echo "No se pudo conectar al esquema $esquema. Revisa la inicialización en Seguridad." >&2
    exit 1
  fi
  sleep 3
done

base="Host=${PGHOST:?};Port=${PGPORT:?};Database=${PGDATABASE:?};SSL Mode=Require;GSS Encryption Mode=Disable;Maximum Pool Size=8"
export ConnectionStrings__Escritura="$base;Username=app_$esquema;Password=${!escritura}"
export ConnectionStrings__Lectura="$base;Username=lectura_$esquema;Password=${!lectura}"
unset "$escritura" "$lectura" JWT_PUBLICA_B64
exec dotnet "$PROYECTO.Api.dll"
