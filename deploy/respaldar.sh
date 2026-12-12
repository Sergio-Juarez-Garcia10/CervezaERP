#!/bin/sh
# Respaldos de la base con pg_dump (formato comprimido).
#   sh respaldar.sh            -> respalda ahora y luego cada INTERVALO_HORAS (así corre el servicio "respaldos")
#   sh respaldar.sh una-vez    -> un solo respaldo y termina
# Usa PGHOST, PGUSER, PGPASSWORD y PGDATABASE. Conserva los últimos RETENCION_DIAS días.
set -eu

DESTINO="${DESTINO:-/respaldos}"
RETENCION_DIAS="${RETENCION_DIAS:-14}"
INTERVALO_HORAS="${INTERVALO_HORAS:-24}"

respaldar() {
    archivo="$DESTINO/cerveza_$(date -u +%Y-%m-%d_%H%M%S).dump"

    if ! pg_dump -Fc -f "$archivo.tmp"; then
        rm -f "$archivo.tmp"
        echo "ERROR: el respaldo falló."
        return 1
    fi

    # Un respaldo que no se puede leer no sirve: se comprueba antes de darlo por bueno.
    if ! pg_restore -l "$archivo.tmp" > /dev/null; then
        rm -f "$archivo.tmp"
        echo "ERROR: el respaldo salió dañado y se descartó."
        return 1
    fi

    mv "$archivo.tmp" "$archivo"
    echo "Respaldo creado: $archivo ($(du -h "$archivo" | cut -f1))"

    # Borra los respaldos más viejos que la retención.
    find "$DESTINO" -name 'cerveza_*.dump' -mtime +"$RETENCION_DIAS" -exec rm -f {} \;
}

mkdir -p "$DESTINO"

if [ "${1:-}" = "una-vez" ]; then
    respaldar
    exit $?
fi

echo "Servicio de respaldos: cada $INTERVALO_HORAS h, se conservan $RETENCION_DIAS días."
while true; do
    respaldar || true
    sleep $((INTERVALO_HORAS * 3600))
done
