#!/bin/sh
# Aplica, en orden, schema.sql y db/0*.sql. Cada archivo se aplica UNA sola vez:
# queda anotado en la tabla schema_migraciones, así que correrlo de nuevo no repite nada.
# Usa las variables PGHOST, PGUSER, PGPASSWORD y PGDATABASE (las pone docker-compose).
set -eu

SQL_DIR="${SQL_DIR:-/sql}"
sql() { psql -v ON_ERROR_STOP=1 -X -q "$@"; }

echo "Esperando a la base de datos..."
intentos=0
until pg_isready -q; do
    intentos=$((intentos + 1))
    if [ "$intentos" -ge 60 ]; then
        echo "ERROR: la base de datos no respondió."
        exit 1
    fi
    sleep 1
done

sql -c "CREATE TABLE IF NOT EXISTS schema_migraciones (
            nombre      varchar(120) PRIMARY KEY,
            aplicada_en timestamptz  NOT NULL DEFAULT now())"

# Si la base ya trae las tablas del sistema pero no tiene historial, aplicar schema.sql fallaría a la mitad.
# Es mejor detenerse con una explicación clara.
tablas_previas=$(sql -At -c "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public' AND table_name = 'productos'")
aplicadas=$(sql -At -c "SELECT count(*) FROM schema_migraciones")
if [ "$tablas_previas" -gt 0 ] && [ "$aplicadas" -eq 0 ]; then
    echo "ERROR: la base ya tiene tablas, pero no tiene historial de migraciones (schema_migraciones)."
    echo "       Este despliegue espera una base NUEVA. Si necesitas conservar datos existentes, restaura un respaldo"
    echo "       (docs/DESPLIEGUE.md) en lugar de aplicar las migraciones sobre una base ya creada."
    exit 1
fi

for archivo in "$SQL_DIR/schema.sql" "$SQL_DIR"/db/0*.sql; do
    [ -f "$archivo" ] || continue
    nombre=$(basename "$archivo")

    ya=$(sql -At -c "SELECT 1 FROM schema_migraciones WHERE nombre = '$nombre'")
    if [ -n "$ya" ]; then
        echo "  ya aplicada: $nombre"
        continue
    fi

    echo "  aplicando:   $nombre"
    # Los scripts que traen su propio BEGIN/COMMIT se ejecutan tal cual; los demás, dentro de una transacción.
    if grep -qiE '^[[:space:]]*BEGIN;' "$archivo"; then
        sql -f "$archivo"
    else
        sql --single-transaction -f "$archivo"
    fi
    sql -c "INSERT INTO schema_migraciones (nombre) VALUES ('$nombre')"
done

echo "Base de datos al día."
