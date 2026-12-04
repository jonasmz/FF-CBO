# Impresora de tickets

Preparación de la PC de caja para imprimir tickets por WebUSB ([SPEC-F10](frontend/specs/F10-impresion.md)). Se hace una vez por PC.

Impresora de referencia: Xprinter XP-V320N, USB, ESC/POS, papel de 80 mm.

## Requisitos

- **Chrome.** WebUSB no existe en Firefox. En otros navegadores basados en Chromium (Edge, Brave) puede funcionar: se comprueba en la consola (F12) con `'usb' in navigator`, que debe dar `true`.
- La aplicación abierta por HTTPS, o en `http://localhost` en desarrollo.
- Ningún driver del sistema puede estar usando la impresora: WebUSB necesita tomarla en exclusiva.

## Linux (Debian, Fedora)

El módulo `usblp` del núcleo toma las impresoras USB, y por defecto un usuario común no tiene permiso sobre el dispositivo.

1. Conectar y encender la impresora, y buscar su identificador:

    ```sh
    lsusb
    # Bus 001 Device 007: ID 0483:5743 ...   ← VID:PID, por ejemplo
    ```

2. Dar permiso al usuario con sesión iniciada. Reemplazar `0483` y `5743` por los valores de `lsusb`:

    ```sh
    echo 'SUBSYSTEM=="usb", ATTRS{idVendor}=="0483", ATTRS{idProduct}=="5743", TAG+="uaccess"' \
        | sudo tee /etc/udev/rules.d/70-impresora-tickets.rules
    sudo udevadm control --reload-rules
    ```

3. Evitar que `usblp` tome la impresora, y descargarlo si ya está cargado:

    ```sh
    echo 'blacklist usblp' | sudo tee /etc/modprobe.d/impresora-tickets.conf
    sudo modprobe -r usblp
    ```

    CUPS sigue funcionando con otras impresoras USB: su *backend* no depende de `usblp`.

4. Desconectar y volver a conectar la impresora.

## Windows 10

El driver de Xprinter, o el genérico de Windows, toma la impresora. Hay que asignarle WinUSB con [Zadig](https://zadig.akeo.ie/):

1. Conectar y encender la impresora.
2. Abrir Zadig y elegir **Options → List All Devices**.
3. Elegir la impresora en la lista. Si tiene varias interfaces, la de impresora.
4. Elegir **WinUSB** como driver y tocar **Replace Driver**.
5. Desconectar y volver a conectar la impresora.

Desde entonces, la impresora deja de figurar en las impresoras de Windows: solo la usa la aplicación. Para revertirlo: Administrador de dispositivos → la impresora → **Desinstalar el dispositivo**, marcando que se borre el driver, y volver a conectarla.

## Vincular y probar

1. En la aplicación, abrir **Operación → Impresora**.
2. Tocar **Vincular impresora** y elegirla en la ventana de Chrome. Si no aparece, usar **Buscar entre todos los dispositivos**: algunas impresoras no se anuncian como tales.
3. Tocar **Imprimir prueba**. El ticket debe salir cortado, con la regla de 48 columnas completa en una línea, y con `áéíóú ñÑ ¿¡` bien impresos.
4. Si los acentos salen mal, cambiar **Tabla de caracteres** por otro número, guardar y repetir la prueba. Valores habituales para PC858: 19 y 16.
5. Tocar **Abrir cajón**: el cajón debe abrirse.

## Problemas frecuentes

| Síntoma | Causa probable |
|---|---|
| "El sistema está usando la impresora" | En Linux, `usblp` cargado (paso 3). En Windows, falta WinUSB |
| La impresora no aparece al vincular | Falta el permiso de udev (paso 2), o el driver de Windows la ocupa |
| "Este navegador no permite conectar impresoras USB" | Navegador sin WebUSB: usar Chrome |
| Sale el ticket, pero el cajón no abre | El cajón va conectado al puerto RJ11 de la impresora, no a la PC |
