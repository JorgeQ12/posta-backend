\set ON_ERROR_STOP on
\getenv clave_seguridad CLAVE_SEGURIDAD
\getenv clave_admision CLAVE_ADMISION
\getenv clave_tarifas CLAVE_TARIFAS
\getenv clave_lectura_seguridad CLAVE_LECTURA_SEGURIDAD
\getenv clave_lectura_admision CLAVE_LECTURA_ADMISION
\getenv clave_lectura_tarifas CLAVE_LECTURA_TARIFAS

BEGIN;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;

-- En una base existente se conservan las credenciales y los datos.
SELECT format('CREATE ROLE %I LOGIN PASSWORD %L', nombre, clave)
FROM (VALUES
    ('app_seguridad', :'clave_seguridad'),
    ('app_admision', :'clave_admision'),
    ('app_tarifas', :'clave_tarifas'),
    ('lectura_seguridad', :'clave_lectura_seguridad'),
    ('lectura_admision', :'clave_lectura_admision'),
    ('lectura_tarifas', :'clave_lectura_tarifas')
) AS roles(nombre, clave)
WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = nombre)
\gexec

-- En PostgreSQL administrado, el creador de los roles no es superusuario.
\if :{?render}
GRANT app_seguridad, app_admision, app_tarifas TO CURRENT_USER;
\endif

CREATE SCHEMA IF NOT EXISTS seguridad AUTHORIZATION app_seguridad;
ALTER ROLE app_seguridad SET search_path TO seguridad;
ALTER ROLE lectura_seguridad SET search_path TO seguridad;
ALTER ROLE lectura_seguridad SET default_transaction_read_only = on;
GRANT USAGE ON SCHEMA seguridad TO lectura_seguridad;
GRANT SELECT ON ALL TABLES IN SCHEMA seguridad TO lectura_seguridad;
ALTER DEFAULT PRIVILEGES FOR ROLE app_seguridad IN SCHEMA seguridad
    GRANT SELECT ON TABLES TO lectura_seguridad;

CREATE SCHEMA IF NOT EXISTS admision AUTHORIZATION app_admision;
ALTER ROLE app_admision SET search_path TO admision;
ALTER ROLE lectura_admision SET search_path TO admision;
ALTER ROLE lectura_admision SET default_transaction_read_only = on;
GRANT USAGE ON SCHEMA admision TO lectura_admision;
GRANT SELECT ON ALL TABLES IN SCHEMA admision TO lectura_admision;
ALTER DEFAULT PRIVILEGES FOR ROLE app_admision IN SCHEMA admision
    GRANT SELECT ON TABLES TO lectura_admision;

CREATE SCHEMA IF NOT EXISTS tarifas AUTHORIZATION app_tarifas;
ALTER ROLE app_tarifas SET search_path TO tarifas;
ALTER ROLE lectura_tarifas SET search_path TO tarifas;
ALTER ROLE lectura_tarifas SET default_transaction_read_only = on;
GRANT USAGE ON SCHEMA tarifas TO lectura_tarifas;
GRANT SELECT ON ALL TABLES IN SCHEMA tarifas TO lectura_tarifas;
ALTER DEFAULT PRIVILEGES FOR ROLE app_tarifas IN SCHEMA tarifas
    GRANT SELECT ON TABLES TO lectura_tarifas;

COMMIT;
