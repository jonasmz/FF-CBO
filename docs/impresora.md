# Impresora de tickets

Instalación de la impresora y del agente local en la PC de caja ([SPEC-F10](frontend/specs/F10-impresion.md)). Se hace una vez por PC.

La aplicación web arma el ticket y se lo envía al **agente**, un programa que corre en la PC de caja y lo pasa sin cambios a la impresora del sistema. La impresora se instala como cualquier otra: **no se modifica el sistema** y el agente no necesita permisos de administrador.

Impresora de referencia: Xprinter XP-V320N, USB, ESC/POS, papel de 80 mm.

## 1. Instalar la impresora

### Windows 10

Instalar el driver de Xprinter (sitio del fabricante o CD de la impresora) y conectarla por USB. Debe figurar en **Configuración → Dispositivos → Impresoras y escáneres**. Anotar su nombre exacto.

### Linux (Debian, Fedora)

Agregarla en CUPS como cola sin filtro, desde `http://localhost:631` → **Administración → Añadir impresora**:

1. Elegir la impresora USB de Xprinter.
2. En el fabricante, elegir **Raw**, y en el modelo, **Raw Queue**.
3. Anotar el nombre de la cola, por ejemplo `XP-V320N`.

Es lo mismo que agregar cualquier impresora: no afecta a las demás, y se quita borrando la cola.

## 2. Publicar el agente

En una PC de desarrollo, desde la raíz del repositorio:

```sh
# Windows
dotnet publish src/BuenaOnda.PrintAgent -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o dist/print-agent-win
# Linux
dotnet publish src/BuenaOnda.PrintAgent -c Release -r linux-x64 --self-contained -p:PublishSingleFile=true -o dist/print-agent-linux
```

Cada carpeta lleva el ejecutable y `appsettings.json`. No hace falta instalar .NET en la PC de caja.

## 3. Configurar

En `appsettings.json`, junto al ejecutable, poner el dominio de la aplicación en `AllowedOrigins`. El agente rechaza los pedidos de cualquier otra página:

```json
"Agent": {
  "Port": 17845,
  "AllowedOrigins": [ "https://DOMINIO" ],
  "DumpDirectory": null
}
```

El puerto debe seguir siendo 17845: es el que usa la aplicación.

## 4. Dejarlo arrancando con la sesión

### Windows 10

1. Copiar la carpeta a `%LOCALAPPDATA%\BuenaOnda\PrintAgent`.
2. Abrir `shell:startup` (Win + R) y crear ahí un acceso directo a `buena-onda-print-agent.exe`.
3. Ejecutarlo una vez, o cerrar e iniciar sesión. No abre ninguna ventana.

### Linux

```sh
mkdir -p ~/.local/share/buena-onda ~/.config/systemd/user
cp -r dist/print-agent-linux ~/.local/share/buena-onda/print-agent
cat > ~/.config/systemd/user/buena-onda-print-agent.service <<'EOF'
[Unit]
Description=Agente de impresión de Buena Onda

[Service]
ExecStart=%h/.local/share/buena-onda/print-agent/buena-onda-print-agent
Restart=on-failure

[Install]
WantedBy=default.target
EOF
systemctl --user daemon-reload
systemctl --user enable --now buena-onda-print-agent
```

Es un servicio del usuario: no usa `sudo` ni cambia la configuración del sistema.

## 5. Elegir la impresora y probar

1. En la aplicación, abrir **Operación → Impresora**. La primera vez, Chrome pide permiso para acceder a los dispositivos de la red local: aceptarlo.
2. Elegir la impresora en la lista y guardar.
3. Tocar **Imprimir prueba**. El ticket debe salir cortado, con la regla de 48 columnas completa en una línea, y con `áéíóú ñÑ ¿¡` bien impresos.
4. Si los acentos salen mal, cambiar **Tabla de caracteres** por otro número, guardar y repetir. Valores habituales para PC858: 19 y 16.
5. Tocar **Abrir cajón**: el cajón debe abrirse.

## Probar sin impresora

Con `DumpDirectory`, el agente agrega la impresora `Archivo`, que guarda cada trabajo como `.bin` en esa carpeta:

```sh
dotnet run --project src/BuenaOnda.PrintAgent -- --Agent:DumpDirectory=/tmp/tickets
```

En desarrollo, `AllowedOrigins` ya incluye `http://localhost:4200`.

## Problemas frecuentes

| Síntoma | Causa probable |
|---|---|
| "No se pudo conectar con el agente" | El agente no está corriendo, o Chrome no tiene el permiso de red local |
| "Origen no permitido" | Falta el dominio de la aplicación en `AllowedOrigins` |
| Imprime símbolos en lugar del ticket | En Windows, el driver procesa el trabajo: revisar que sea el de Xprinter. En Linux, la cola no es **Raw** |
| Sale el ticket, pero el cajón no abre | El cajón va conectado al puerto RJ11 de la impresora, no a la PC |
