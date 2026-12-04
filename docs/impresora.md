# Impresora de tickets

Instalación de la impresora y del agente local en la PC de caja ([SPEC-F10](frontend/specs/F10-impresion.md)). Se hace una vez por PC.

La aplicación web arma el ticket y se lo envía al **agente**, un programa que corre en la PC de caja y lo pasa sin cambios a la impresora del sistema. La impresora se instala como cualquier otra; el agente se instala como servicio del sistema, con permisos de administrador solo para instalarlo.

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

## 2. Descargar el agente

En la aplicación, con un usuario ADMIN, abrir **Administración → Agente de impresión** y descargar el paquete de la PC de caja:

| Sistema | Archivo |
|---|---|
| Windows 10 u 11, 64 bits | `buena-onda-print-agent-windows-x64.zip` |
| Linux con systemd, 64 bits | `buena-onda-print-agent-linux-x64.tar.gz` |

El agente es **autónomo**: un solo ejecutable que trae .NET, así que no hay que instalar nada más. El paquete ya trae `appsettings.json` con el dominio de la aplicación en `AllowedOrigins` (en producción, `https://DOMAIN`), y el agente rechaza los pedidos de cualquier otra página. El puerto debe seguir siendo 17845: es el que usa la aplicación.

No se usa compilación AOT: no puede generar el ejecutable de Windows desde Linux, donde se construye la imagen.

## 3. Instalar como servicio

El agente queda como servicio del sistema: arranca con la PC, antes de iniciar sesión, y se reinicia solo si falla. Para actualizarlo, descargar el paquete de nuevo e instalarlo encima.

### Windows

1. Extraer el `.zip`.
2. Abrir `instalar.cmd` y aceptar el pedido de permisos de administrador. Si Windows SmartScreen avisa, elegir **Más información → Ejecutar de todas formas**.

Se copia a `C:\Program Files\BuenaOnda\PrintAgent` y se registra el servicio `BuenaOndaPrintAgent` (**Buena Onda - Agente de impresión**), con inicio automático y la cuenta **Servicio local**, sin privilegios. Sus mensajes quedan en el **Visor de eventos → Aplicación**. Para quitarlo, abrir `desinstalar.cmd`.

Si la impresora no figura en la lista, probar el servicio con la cuenta del sistema: `sc.exe config BuenaOndaPrintAgent obj= LocalSystem` y reiniciarlo.

### Linux

```sh
tar xzf buena-onda-print-agent-linux-x64.tar.gz
sudo ./buena-onda-print-agent/instalar.sh
```

Se copia a `/opt/buena-onda/print-agent` y se registra el servicio de systemd `buena-onda-print-agent`, que corre con un usuario temporal sin privilegios (`DynamicUser`). Estado y mensajes: `systemctl status buena-onda-print-agent` y `journalctl -u buena-onda-print-agent`. Para quitarlo: `sudo ./buena-onda-print-agent/desinstalar.sh`.

### Instalaciones anteriores

Si el agente ya arrancaba con la sesión, quitar ese arranque antes de instalar el servicio, porque ocupan el mismo puerto:

- Windows: borrar el acceso directo de `shell:startup` y la carpeta `%LOCALAPPDATA%\BuenaOnda\PrintAgent`.
- Linux: `systemctl --user disable --now buena-onda-print-agent` y borrar `~/.config/systemd/user/buena-onda-print-agent.service`.

### Publicar el agente a mano

La imagen de la API lo publica en el `Dockerfile`. En desarrollo, para que la descarga funcione:

```sh
sh src/BuenaOnda.PrintAgent/publish.sh dist/print-agent
```

Deja `dist/print-agent/windows` y `dist/print-agent/linux`, cada una con el ejecutable, `appsettings.json` y los instaladores. La API los lee de `PrintAgent:Directory` y escribe en el paquete el origen de `PrintAgent:AllowedOrigin` (sin él, el de la propia API).

## 4. Elegir la impresora y probar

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
| "No se pudo conectar con el agente" | El servicio no está corriendo (ver su estado), o Chrome no tiene el permiso de red local |
| "Origen no permitido" | Falta el dominio de la aplicación en `AllowedOrigins`: descargar el paquete desde el mismo dominio, o corregir `appsettings.json` en la carpeta instalada y reiniciar el servicio |
| Imprime símbolos en lugar del ticket | En Windows, el driver procesa el trabajo: revisar que sea el de Xprinter. En Linux, la cola no es **Raw** |
| Sale el ticket, pero el cajón no abre | El cajón va conectado al puerto RJ11 de la impresora, no a la PC |
