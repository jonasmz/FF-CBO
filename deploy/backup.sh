#!/bin/sh
# Copia de seguridad de la base en deploy/backups/, en formato comprimido de pg_dump.
# Uso: ./backup.sh            (con Podman: COMPOSE="podman compose" ./backup.sh)
set -eu
cd "$(dirname "$0")"
compose="${COMPOSE:-docker compose}"

# La copia contiene datos personales y credenciales cifradas.
umask 077
mkdir -p backups
file="backups/buena-onda-$(date -u +%Y%m%dT%H%M%SZ).dump"

$compose exec -T postgres sh -c 'pg_dump --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" --format custom' \
    > "$file.partial"
mv "$file.partial" "$file"
echo "$file"
