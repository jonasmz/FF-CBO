# SPEC-F10: Impresión de tickets

**Depende de:** F05, F06 · **Backend:** sin cambios en la API; agente local nuevo (SF-04)
**Endpoints:** `/sales/{id}`, `/adjustments`, `/refunds`, `/payment-methods`, `/settings`, `/tables`, `/employees` · **Cambio de API:** ninguno

## Objetivo

Ver e imprimir el ticket de una venta completada, con sus anulaciones, cortesías y reintegros, en una impresora térmica ESC/POS de la PC de caja, y abrir el cajón de dinero.

No incluye pre-cuenta, comandas de cocina, cierre de caja ni comprobantes fiscales.

## Contexto

La API corre en un servidor remoto (`docs/despliegue.md`): no ve la impresora. El navegador arma el ticket en bytes ESC/POS y se los envía a un **agente local**, un programa chico que corre en la PC de caja y los manda sin cambios a la impresora del sistema.

La impresora queda instalada como cualquier otra, con su driver en Windows o en CUPS en Linux. **No se modifica el sistema** de la PC: ni drivers alternativos, ni módulos del núcleo, ni reglas de permisos. El agente corre con el usuario de la sesión y no necesita permisos de administrador.

| Dato | Valor |
|---|---|
| Impresora de referencia | Xprinter XP-V320N, USB, ESC/POS, papel de 80 mm |
| Ancho | 48 columnas con la fuente A |
| Navegador | Chrome en las PC de caja; el agente no depende del navegador |
| Sistema de la PC de caja | Debian o Windows 10, sin definir: el agente funciona en los dos |

## Agente local

Programa .NET (`src/BuenaOnda.PrintAgent`), publicado como un solo ejecutable para Windows y Linux.

| Aspecto | Decisión |
|---|---|
| Escucha | Solo en `http://127.0.0.1:17845`: no es accesible desde la red |
| Orígenes | Solo acepta pedidos del navegador desde los orígenes configurados (`AllowedOrigins`); cualquier otro recibe 403. Responde las comprobaciones previas de CORS y de acceso a la red local de Chrome |
| `GET /printers` | Impresoras del sistema: `{ "printers": ["XP-V320N", ...] }` |
| `POST /print?printer=NOMBRE` | Cuerpo `application/octet-stream` con los bytes ESC/POS, hasta 64 KB. 204 si se encoló; 404 si la impresora no existe; 502 si el sistema rechazó el trabajo. Los errores llevan `{ "message": "..." }` en castellano |
| Windows | Envía el trabajo como `RAW` por la cola de impresión de Windows (`winspool`) |
| Linux | Envía el trabajo con `lp -d NOMBRE -o raw`; lista con `lpstat -e` |
| Modo de prueba | Con `DumpDirectory`, ofrece la impresora `Archivo` que guarda cada trabajo como `.bin` en esa carpeta: permite probar sin impresora |
| Arranque | Al iniciar la sesión del usuario: acceso directo en Inicio en Windows, servicio de usuario de systemd en Linux |

La aplicación web se conecta a `http://127.0.0.1:17845`. Desde HTTPS, Chrome lo admite porque es la propia PC, y la primera vez pide permiso para acceder a la red local: hay que aceptarlo. La política de seguridad de Caddy (`connect-src`) debe permitir ese origen.

## Pantallas

| Lugar | Contenido |
|---|---|
| Venta (`/sales/{id}`) | Botón **Ticket** en las ventas completadas: vista previa e **Imprimir** |
| `/printer` (menú Operación) | Estado del agente, impresora elegida, impresión de prueba con su vista previa y apertura del cajón de prueba. Opciones de la PC: abrir el cajón al imprimir y tabla de caracteres |

## Reglas

| ID | Regla |
|---|---|
| RU-10-01 | El ticket se imprime solo al tocar **Imprimir**; nunca automáticamente |
| RU-10-02 | Solo las ventas `COMPLETED` ofrecen el ticket; se puede reimprimir las veces que haga falta |
| RU-10-03 | La impresora y las opciones se eligen por PC y navegador, no por usuario. ADMIN y CASHIER pueden cambiarlas |
| RU-10-04 | La vista previa funciona sin agente ni impresora. Si el agente no responde o no hay impresora elegida, **Imprimir** avisa y ofrece ir a `/printer`. Un error de impresión nunca cambia la venta |
| RU-10-05 | El ticket muestra solo lo confirmado: los ajustes y reintegros pendientes o cancelados no aparecen |
| RU-10-06 | Si la venta tiene cobros en un medio que afecta la caja (`affectsCashBalance`) y la opción de la PC está activa (por defecto, sí), se abre el cajón al imprimir |
| RU-10-07 | Leyenda obligatoria al pie: `NO VÁLIDO COMO FACTURA` |
| RU-10-08 | Fechas en la zona del restaurante. Importes sin símbolo, con dos decimales; el código de moneda de la configuración acompaña a los totales |
| RU-10-09 | Mientras imprime, el botón queda ocupado y no se reenvía (RU-G-04) |

## Contenido del ticket

```
            BUENA ONDA                 ← nombre, doble alto, centrado
      Av. Siempre Viva 742             ← dirección y teléfono, si hay
          Tel. 11-5555-5555
------------------------------------------------
Venta N° 123                  03/12/2026 21:40   ← fecha de completada
Mesa 4 · Atendió: Juan Pérez                     ← o "Venta directa"; sin empleado, se omite
------------------------------------------------
2 x Hamburguesa completa              12.000,00
    (sin cebolla)                                 ← observaciones de la línea
1 x Gaseosa lata                       1.500,00
------------------------------------------------
Subtotal                              13.500,00
Descuento Happy hour                  -1.350,00   ← uno por descuento aplicado
TOTAL ARS                             12.150,00   ← negrita, doble alto
Anulación 1 x Gaseosa lata            -1.500,00   ← ajustes confirmados
Cortesía de la venta                    -650,00
TOTAL A PAGAR ARS                     10.000,00   ← solo si hubo ajustes
------------------------------------------------
Efectivo                              10.000,00   ← cobros sumados por medio
Reintegro (Efectivo)                  -2.000,00   ← devoluciones de reintegros confirmados
Saldo pendiente                            0,00   ← solo si no es 0
------------------------------------------------
           NO VÁLIDO COMO FACTURA
        Impreso 03/12/2026 21:45
```

Los textos largos se cortan en varias líneas sin partir palabras; el importe va alineado a la derecha en la última. Los caracteres que la página de códigos no tiene se reemplazan por su versión sin acento.

## Diseño

| Área | Elementos |
|---|---|
| `src/BuenaOnda.PrintAgent` | Agente local: API mínima, control de orígenes, impresoras de Windows, CUPS y archivo |
| `core/printing/escpos` | Codificador ESC/POS: inicializar, página de códigos, alineación, negrita, doble alto, corte parcial (`GS V 66 n`), pulso al cajón (`ESC p 0`), y armado de columnas de 48 caracteres |
| `core/printing/print-agent` | Cliente del agente con `fetch`, sin los interceptores de la API: estado, impresoras e impresión |
| `core/printing/printer-settings` | Opciones de la PC en `localStorage`: impresora, abrir el cajón al imprimir y tabla de caracteres |
| `shared/ticket-preview` | Vista previa de las líneas del ticket en 48 columnas, con negrita y doble alto |
| `features/printing` | Página `/printer`, ticket de prueba y plantilla del ticket de venta, que recibe los datos y devuelve las líneas |
| `features/sales` | Botón y diálogo del ticket en la venta; reúne la venta, sus ajustes y reintegros, los medios de pago, la mesa, el empleado y la configuración |

La plantilla es una función pura, de los datos a las líneas; la misma lista se muestra en la vista previa y se convierte en bytes para imprimir.

### Página de códigos

Se usa la PC858 (Europa occidental con €), seleccionada con `ESC t n`. El número `n` depende del firmware: por defecto 19, y se puede cambiar en cada PC desde `/printer` si la impresión de prueba, que imprime `áéíóú ñÑ ü ¿¡ °`, sale mal.

## Instalación en la PC de caja

Se documenta en [`docs/impresora.md`](../../impresora.md): instalar la impresora como cualquier otra (driver de Xprinter en Windows, CUPS como cola sin filtro en Linux), copiar el agente, configurar `AllowedOrigins` y dejarlo arrancando con la sesión.

## Etapas

### Etapa 1: codificador y plantilla

- [x] Codificador ESC/POS y plantilla del ticket de venta.
- [x] Prueba mínima de la plantilla: columnas, cortes de línea, importes negativos y omisión de lo no confirmado.

**Hecho cuando:** la prueba de la plantilla pasa con una venta con descuento, una anulación, una cortesía y un reintegro.

### Etapa 2: agente local

- [x] Proyecto `BuenaOnda.PrintAgent`: endpoints, control de orígenes, impresión en Windows y CUPS, y modo de prueba a archivo. La impresión en Windows compila, pero falta probarla en una PC con Windows.
- [x] `docs/impresora.md`: instalación de la impresora y del agente en Windows y Linux.

**Hecho cuando:** con el modo de prueba, un `POST /print` desde un origen permitido deja el archivo con los bytes, y uno desde otro origen recibe 403.

### Etapa 3: pantalla de impresora y vista previa

- [x] Cliente del agente, opciones de la PC y página `/printer` en el menú, para ADMIN y CASHIER. Reemplaza la vinculación WebUSB.
- [x] Vista previa, impresión de prueba y apertura del cajón de prueba.
- [x] `connect-src` del agente en el Caddyfile.
- [x] Validación con la XP-V320N real: la prueba sale cortada, en 48 columnas y con los acentos correctos con la tabla 19. Falta probar el cajón.

**Hecho cuando:** `/printer` muestra la vista previa de la prueba sin agente; con el agente en modo de prueba elige `Archivo` e imprime. Con la XP-V320N real, la prueba sale cortada, con los acentos correctos, y el cajón se abre.

### Etapa 4: ticket de venta

- [x] Botón **Ticket** en la venta completada, con vista previa, **Imprimir**, avisos de RU-10-04 y apertura del cajón de RU-10-06.
- [x] Validación con la venta real y la XP-V320N.

**Hecho cuando:** en una venta completada con descuento, una anulación, una cortesía y un reintegro en efectivo, la vista previa y el ticket impreso coinciden con el modelo, y el cajón se abre. Sin agente, la vista previa se ve y **Imprimir** avisa sin cambiar la venta.
