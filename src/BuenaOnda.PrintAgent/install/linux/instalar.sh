#!/bin/sh
# Instala o actualiza el agente de impresión como servicio de systemd: arranca con la PC y se reinicia si falla.
# Uso: sudo ./instalar.sh
set -eu

if [ "$(id -u)" -ne 0 ]; then
    exec sudo "$0" "$@"
fi

name=buena-onda-print-agent
source=$(cd "$(dirname "$0")" && pwd)
target=/opt/buena-onda/print-agent
unit=/etc/systemd/system/$name.service

systemctl stop "$name" 2>/dev/null || true

rm -rf "$target"
mkdir -p "$target"
cp -a "$source"/. "$target"/
rm -f "$target"/instalar.sh "$target"/desinstalar.sh
chmod 755 "$target/$name"

# Usuario temporal sin privilegios (DynamicUser): solo necesita CUPS, que acepta trabajos de cualquier usuario.
cat > "$unit" <<UNIT
[Unit]
Description=Agente de impresión de Buena Onda
After=network.target cups.service

[Service]
Type=notify
ExecStart=$target/$name
Restart=on-failure
RestartSec=5
DynamicUser=yes
NoNewPrivileges=yes
ProtectHome=yes

[Install]
WantedBy=multi-user.target
UNIT

systemctl daemon-reload
systemctl enable --now "$name"

echo "Agente instalado en $target y corriendo como servicio $name."
echo "Estado: systemctl status $name"
