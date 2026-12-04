#!/bin/sh
# Detiene y quita el servicio del agente de impresión.
# Uso: sudo ./desinstalar.sh
set -eu

if [ "$(id -u)" -ne 0 ]; then
    exec sudo "$0" "$@"
fi

name=buena-onda-print-agent

systemctl disable --now "$name" 2>/dev/null || true
rm -f "/etc/systemd/system/$name.service"
systemctl daemon-reload
rm -rf /opt/buena-onda/print-agent
rmdir /opt/buena-onda 2>/dev/null || true

echo "Agente desinstalado."
