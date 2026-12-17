#!/bin/sh
# Actualiza el sistema a la última versión del repositorio, con un respaldo de la base antes.
# Se ejecuta en el servidor, desde la carpeta del proyecto:  sh deploy/actualizar.sh
set -eu

echo "1/4 Respaldo de la base de datos..."
docker compose exec -T respaldos sh /scripts/respaldar.sh una-vez

echo "2/4 Descargando la versión nueva..."
git pull --ff-only

echo "3/4 Reconstruyendo y reiniciando (las migraciones nuevas se aplican solas)..."
docker compose up -d --build

echo "4/4 Estado:"
docker compose ps
