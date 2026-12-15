#!/usr/bin/env bash
# Copia integral y cifrada, subida a MEGA y rotada. Pensado para cron (docs/despliegue.md).
#
#   ./backup-offsite.sh                 copia, sube y rota
#   ./backup-offsite.sh --test-alert    solo envía el correo de aviso, para probarlo
#
# Requiere MEGAcmd con la sesión iniciada, age y backup.conf (ver backup.conf.example).
set -Eeuo pipefail
cd "$(dirname "$0")"
umask 077

AGE_RECIPIENT=""
ALERT_EMAIL=""
MEGA_DIR="/buena-onda-backups"
KEEP_DAILY=30
KEEP_WEEKLY=12
KEEP_MONTHLY=12
# Subir o no las imágenes de Docker de cada versión.
UPLOAD_IMAGES=true
KEEP_IMAGES=2
KEEP_LOCAL=7
# Archivo de variables de Compose.
ENV_FILE=".env"
# shellcheck source=/dev/null
[ -f backup.conf ] && . ./backup.conf

step="inicio"
work=""

say() { printf '%s %s\n' "$(date '+%F %T')" "$*"; }

# Valor de una variable de .env, sin las comillas que Compose admite.
env_value() {
    sed -n "s/^$1=//p" "$ENV_FILE" | tail -1 | sed -e 's/^"\(.*\)"$/\1/' -e "s/^'\(.*\)'$/\1/"
}

send_alert() {
    local subject="$1" body="$2" host port security from user password scheme
    [ -n "$ALERT_EMAIL" ] || { say "Sin ALERT_EMAIL: no se envía aviso." >&2; return 1; }
    host="$(env_value EMAIL_HOST)"
    port="$(env_value EMAIL_PORT)"
    security="$(env_value EMAIL_SECURITY)"
    from="$(env_value EMAIL_FROM)"
    user="$(env_value EMAIL_USERNAME)"
    password="$(env_value EMAIL_PASSWORD)"
    scheme=smtp
    [ "$security" = "SslOnConnect" ] && scheme=smtps
    local tls=()
    [ "$security" = "None" ] || tls=(--ssl-reqd)

    # Las credenciales van por un descriptor y no por la línea de órdenes, visible con ps.
    printf 'From: %s\r\nTo: %s\r\nSubject: %s\r\nDate: %s\r\nContent-Type: text/plain; charset=UTF-8\r\n\r\n%s\r\n' \
        "$from" "$ALERT_EMAIL" "$subject" "$(date -R)" "$body" |
        curl --silent --show-error --max-time 60 "${tls[@]}" \
            --config <(printf 'user = "%s:%s"\n' "${user//\"/\\\"}" "${password//\"/\\\"}") \
            --url "$scheme://$host:${port:-587}" \
            --mail-from "$from" --mail-rcpt "$ALERT_EMAIL" --upload-file -
}

on_exit() {
    local status=$?
    trap - EXIT
    [ -z "$work" ] || rm -rf "$work"
    if [ "$status" -ne 0 ]; then
        say "FALLO en: $step (código $status)" >&2
        send_alert "Copia de seguridad fallida en $(hostname)" \
            "La copia de seguridad del $(date '+%F %H:%M') falló en el paso: $step (código $status).
No se borró ninguna copia anterior de ese grupo.
Revisar $(pwd)/backups/offsite.log" || say "No se pudo enviar el aviso por correo." >&2
    fi
    exit "$status"
}
trap on_exit EXIT

if [ "${1:-}" = "--test-alert" ]; then
    step="envío del aviso de prueba"
    send_alert "Prueba de aviso de copias en $(hostname)" "El aviso por correo de las copias de seguridad funciona."
    say "Aviso de prueba enviado a $ALERT_EMAIL."
    exit 0
fi

mega() { timeout 3600 "$@"; }

# MEGAcmd dibuja barras de progreso: su salida solo se muestra si la orden falla.
transfer() {
    mega "$@" > "$work/mega.log" 2>&1 < /dev/null || {
        tr '\r' '\n' < "$work/mega.log" | grep -v TRANSFERRING | tail -5 >&2
        return 1
    }
}

# Archivos de una carpeta remota que siguen el patrón, del más antiguo al más nuevo.
remote_files() {
    local listing
    listing="$(mega mega-ls "$1")" || return 1
    printf '%s\n' "$listing" | grep -E "$2" | sort || true
}

ensure_folder() {
    mega mega-ls "$1" > /dev/null 2>&1 || mega mega-mkdir -p "$1" > /dev/null
}

# Sube y vuelve a descargar: solo se da por buena si lo que quedó en MEGA es idéntico.
upload() {
    local file="$1" folder="$2" name
    name="$(basename "$file")"
    ensure_folder "$folder"
    transfer mega-put "$file" "$folder/"
    rm -rf "$work/check"
    mkdir "$work/check"
    transfer mega-get "$folder/$name" "$work/check/"
    cmp -s "$file" "$work/check/$name"
    rm -rf "$work/check"
}

# Conserva las N más recientes. Por cantidad y no por antigüedad: si las copias dejan de
# generarse, no se borra lo que ya había.
rotate() {
    local folder="$1" keep="$2" pattern="$3" files total name
    files="$(remote_files "$folder" "$pattern")"
    total=$(printf '%s' "$files" | grep -c . || true)
    [ "$total" -gt "$keep" ] || return 0
    printf '%s\n' "$files" | head -n "$((total - keep))" | while read -r name; do
        mega mega-rm -f "$folder/$name" < /dev/null > /dev/null
        say "Borrada de $folder: $name"
    done
}

step="comprobación de requisitos"
[[ "$UPLOAD_IMAGES" == true || "$UPLOAD_IMAGES" == false ]] || { say "UPLOAD_IMAGES debe ser true o false." >&2; exit 2; }
[[ "$AGE_RECIPIENT" == age1* ]] || { say "Falta AGE_RECIPIENT en backup.conf." >&2; exit 2; }
for command in age mega-put mega-get mega-ls mega-rm mega-mkdir mega-whoami flock; do
    command -v "$command" > /dev/null || { say "Falta el programa $command." >&2; exit 2; }
done
mkdir -p backups/nightly
exec 9> backups/.offsite.lock
flock -n 9 || { say "Ya hay una copia en marcha." >&2; exit 3; }
step="sesión de MEGA"
mega mega-whoami > /dev/null

step="copia de la base"
work="$(mktemp -d backups/.trabajo-XXXXXX)"
dump="$(./backup.sh < /dev/null | tail -1)"
mv "$dump" backups/nightly/
dump="backups/nightly/$(basename "$dump")"
docker compose exec -T postgres pg_restore -f /dev/null < "$dump"

step="armado de la copia integral"
stamp="$(date -u +%Y%m%dT%H%M%SZ)"
version="$(env_value APP_VERSION)"
mkdir "$work/content"
cp "$dump" "$work/content/base.dump"
cp -p "$ENV_FILE" "$work/content/env"
cp -rp secrets "$work/content/secrets"
{
    echo "fecha_utc=$stamp"
    echo "commit=$(git rev-parse HEAD)"
    echo "app_version=$version"
} > "$work/content/version.txt"
(cd "$work/content" && find . -type f ! -name SHA256SUMS -print0 | sort -z | xargs -0 sha256sum > SHA256SUMS)
bundle="$work/buena-onda-$stamp.tar.age"
tar -C "$work/content" -cf - . | age -r "$AGE_RECIPIENT" -o "$bundle"

pattern='^buena-onda-[0-9]{8}T[0-9]{6}Z\.tar\.age$'
groups=("diarias:$KEEP_DAILY")
[ "$(date +%u)" != "7" ] || groups+=("semanales:$KEEP_WEEKLY")
[ "$(date +%d)" != "01" ] || groups+=("mensuales:$KEEP_MONTHLY")
for group in "${groups[@]}"; do
    step="subida a ${group%:*}"
    upload "$bundle" "$MEGA_DIR/${group%:*}"
    step="rotación de ${group%:*}"
    rotate "$MEGA_DIR/${group%:*}" "${group#*:}" "$pattern"
    say "Copia subida a $MEGA_DIR/${group%:*}."
done

step="rotación local"
find backups/nightly -maxdepth 1 -name 'buena-onda-*.dump' | sort | head -n "-$KEEP_LOCAL" | xargs -r rm -f

# Las imágenes de cada versión, una sola vez: permiten recuperar sin volver a compilar.
if [ "$UPLOAD_IMAGES" = true ]; then
    step="copia de las imágenes"
    images_dir="$MEGA_DIR/imagenes"
    ensure_folder "$images_dir"
    if ! remote_files "$images_dir" '\.tar\.gz\.age$' | grep -q -- "-$version\.tar\.gz\.age$"; then
        images="$work/imagenes-$stamp-$version.tar.gz.age"
        docker save "buena-onda-api:$version" "buena-onda-web:$version" "buena-onda-migrations:$version" |
            gzip | age -r "$AGE_RECIPIENT" -o "$images"
        upload "$images" "$images_dir"
        say "Imágenes de la versión $version subidas."
        step="rotación de las imágenes"
        rotate "$images_dir" "$KEEP_IMAGES" '^imagenes-[0-9]{8}T[0-9]{6}Z-.*\.tar\.gz\.age$'
    fi
fi

say "Copia terminada."
