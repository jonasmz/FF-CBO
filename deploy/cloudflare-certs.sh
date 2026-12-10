#!/bin/sh
# Genera la CA propia y el certificado de cliente de Authenticated Origin Pulls (nivel de zona) en secrets/cloudflare/.
# Uso: ./cloudflare-certs.sh
#   client-ca.pem  lo usa Caddy para verificar a Cloudflare (se queda en el servidor).
#   client.pem + client.key  se suben a Cloudflare (SSL/TLS > Origin Server > Zone-level); después, borrarlos del servidor.
# Vigencia de 10 años: al vencer hay que repetir el procedimiento y volver a subirlo.
set -eu
cd "$(dirname "$0")"

dir=secrets/cloudflare
if [ -e "$dir/client-ca.pem" ]; then
    echo "Ya existe $dir/client-ca.pem: no se sobrescribe. Borrarlo para generar uno nuevo." >&2
    exit 1
fi

umask 077
mkdir -p "$dir"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

openssl req -x509 -newkey rsa:3072 -sha256 -days 3650 -nodes \
    -subj "/CN=buena-onda-origin-pull-ca" -keyout "$work/ca.key" -out "$dir/client-ca.pem"
openssl req -newkey rsa:3072 -nodes -subj "/CN=buena-onda-cloudflare" \
    -keyout "$dir/client.key" -out "$work/client.csr"
printf 'extendedKeyUsage=clientAuth\n' > "$work/ext.cnf"
openssl x509 -req -in "$work/client.csr" -CA "$dir/client-ca.pem" -CAkey "$work/ca.key" -CAcreateserial \
    -days 3650 -sha256 -extfile "$work/ext.cnf" -out "$dir/client.pem"

# Caddy (usuario root del contenedor) y quien suba el certificado leen estos archivos; la carpeta se protege con umask 077.
echo "Listo en $dir/. Subir client.pem y client.key a Cloudflare y luego borrarlos del servidor."
