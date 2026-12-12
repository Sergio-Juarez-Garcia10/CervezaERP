#!/bin/sh
# Restaura un respaldo REEMPLAZANDO los datos actuales de la base.
# Detén la API antes:  docker compose stop api
# Uso:  docker compose run --rm -e CONFIRMAR=SI respaldos sh /restaurar.sh /respaldos/cerveza_2026-12-11_030000.dump
set -eu

ARCHIVO="${1:-}"
if [ ! -f "$ARCHIVO" ]; then
    echo "Uso: restaurar.sh /respaldos/<archivo>.dump"
    echo "Respaldos disponibles:"
    ls -1 /respaldos 2>/dev/null || true
    exit 1
fi

echo "ATENCIÓN: esto REEMPLAZA todos los datos de la base '$PGDATABASE' con los del respaldo:"
echo "          $ARCHIVO"
if [ "${CONFIRMAR:-}" != "SI" ]; then
    echo "Para continuar, vuelve a ejecutar agregando:  -e CONFIRMAR=SI"
    exit 1
fi

pg_restore --clean --if-exists --no-owner --no-privileges -d "$PGDATABASE" "$ARCHIVO"
echo "Respaldo restaurado. Arranca la API:  docker compose start api"
