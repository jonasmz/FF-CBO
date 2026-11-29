#!/bin/sh
# Restaura una copia de backup.sh. La base actual no se borra: queda renombrada.
# Uso: ./restore.sh backups/archivo.dump
set -eu

if [ "$#" -ne 1 ] || [ ! -s "$1" ]; then
    echo "Uso: $0 archivo.dump" >&2
    exit 2
fi

dump="$(cd "$(dirname "$1")" && pwd)/$(basename "$1")"
cd "$(dirname "$0")"
compose="${COMPOSE:-docker compose}"
stamp="$(date -u +%Y%m%d%H%M%S)"

# Ejecuta en el contenedor de PostgreSQL con $STAMP disponible.
in_postgres() {
    $compose exec -T -e STAMP="$stamp" postgres sh -euc "$1"
}

# Primero se restaura aparte: si la copia falla, la base en uso no se toca.
in_postgres 'createdb --username "$POSTGRES_USER" "${POSTGRES_DB}_restore_$STAMP"'
# Los permisos no se toman de la copia: en un servidor nuevo el rol de la API todavía no existe.
if ! in_postgres 'pg_restore --username "$POSTGRES_USER" --dbname "${POSTGRES_DB}_restore_$STAMP" \
        --no-privileges --exit-on-error --single-transaction' < "$dump" ||
    ! in_postgres 'psql --username "$POSTGRES_USER" --dbname "${POSTGRES_DB}_restore_$STAMP" --quiet \
        --file /app-role.sql > /dev/null'; then
    in_postgres 'dropdb --username "$POSTGRES_USER" "${POSTGRES_DB}_restore_$STAMP"'
    echo "No se pudo restaurar la copia. La base en uso no cambió." >&2
    exit 1
fi

# El intercambio es atómico y requiere la API detenida.
$compose stop api
$compose exec -T -e STAMP="$stamp" postgres sh -euc \
    'psql --username "$POSTGRES_USER" --dbname postgres --set ON_ERROR_STOP=1 --quiet --single-transaction \
        --set db="$POSTGRES_DB" --set old="${POSTGRES_DB}_before_$STAMP" \
        --set new="${POSTGRES_DB}_restore_$STAMP"' > /dev/null <<'SQL'
SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = :'db' AND pid <> pg_backend_pid();
ALTER DATABASE :"db" RENAME TO :"old";
ALTER DATABASE :"new" RENAME TO :"db";
SQL
$compose up -d --wait api

echo "Copia restaurada. La base anterior quedó como <base>_before_$stamp; eliminarla cuando ya no haga falta."
