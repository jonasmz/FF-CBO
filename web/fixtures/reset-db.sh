#!/usr/bin/env sh
# Elimina y migra la base de fixtures. La API debe estar detenida.
exec node "$(dirname "$0")/lib/reset-db.mjs"
