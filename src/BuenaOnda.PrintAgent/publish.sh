#!/bin/sh
# Publica el agente para Windows y Linux (x64), cada uno con su instalador como servicio.
# Uso: sh src/BuenaOnda.PrintAgent/publish.sh CARPETA   ->   CARPETA/windows y CARPETA/linux
# La API arma con ellas los paquetes que se descargan desde Administración → Agente de impresión.
set -eu

out=${1:?Indique la carpeta de salida}
here=$(cd "$(dirname "$0")" && pwd)

for target in windows:win-x64 linux:linux-x64; do
    name=${target%%:*}
    rid=${target#*:}

    rm -rf "$out/$name"
    dotnet publish "$here" -c Release -r "$rid" -o "$out/$name"
    # Archivos para IIS y de recursos web: el agente no los usa.
    rm -f "$out/$name/web.config" "$out/$name/aspnetcorev2_inprocess.dll" "$out/$name/"*.staticwebassets.*.json
    cp "$here/install/$name/"* "$out/$name/"
done
