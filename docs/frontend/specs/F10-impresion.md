# SPEC-F10: Impresión de tickets

**Depende de:** F05, F06 · **Backend:** sin cambios (SF-04)
**Endpoints:** `/sales/{id}`, `/adjustments`, `/refunds`, `/payment-methods`, `/settings`, `/tables`, `/employees` · **Cambio de API:** ninguno

## Objetivo

Imprimir el ticket de una venta completada, con sus anulaciones, cortesías y reintegros, en una impresora térmica ESC/POS conectada por USB a la PC de caja, y abrir el cajón de dinero.

No incluye pre-cuenta, comandas de cocina, cierre de caja ni comprobantes fiscales.

## Contexto

La API corre en un servidor remoto (`docs/despliegue.md`): no ve la impresora. El ticket lo arma y lo envía el navegador de la PC de caja por **WebUSB**, en bytes ESC/POS, sin diálogo de impresión.

| Dato | Valor |
|---|---|
| Impresora de referencia | Xprinter XP-V320N, USB, ESC/POS, papel de 80 mm |
| Ancho | 48 columnas con la fuente A |
| Navegador | Chrome (WebUSB exige HTTPS o `localhost`) |
| Sistema de la PC de caja | Debian o Windows 10, sin definir: se documentan los dos |

## Pantallas

| Lugar | Contenido |
|---|---|
| Venta (`/sales/{id}`) | Botón **Imprimir ticket** en las ventas completadas |
| `/printer` (menú Operación) | Impresora de esta PC: vincular, desvincular, estado, impresión de prueba y apertura del cajón de prueba. Opciones de la PC: abrir el cajón al imprimir y tabla de caracteres |

## Reglas

| ID | Regla |
|---|---|
| RU-10-01 | El ticket se imprime solo al tocar **Imprimir ticket**; nunca automáticamente |
| RU-10-02 | Solo las ventas `COMPLETED` ofrecen imprimir; se puede reimprimir las veces que haga falta |
| RU-10-03 | La impresora se vincula por PC y navegador, no por usuario. ADMIN y CASHIER pueden vincularla |
| RU-10-04 | Sin impresora vinculada o conectada, el botón avisa y lleva a `/printer`. Un error de impresión nunca cambia la venta |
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
| `core/printing/escpos` | Codificador ESC/POS: inicializar, página de códigos, alineación, negrita, doble alto, avance, corte parcial (`GS V 66 n`), pulso al cajón (`ESC p 0`), y armado de columnas de 48 caracteres |
| `core/printing/usb-printer` | Servicio WebUSB: `requestDevice` con filtro de clase de impresora (7), reconexión a un dispositivo ya autorizado (`getDevices`), envío por el *endpoint* de salida *bulk* y estado de conexión |
| `core/printing/printer-settings` | Opciones de la PC en `localStorage`: abrir el cajón al imprimir y número de la tabla de caracteres |
| `features/printing` | Página `/printer` y plantilla del ticket de venta, que recibe los datos y devuelve los bytes |
| `features/sales` | Botón en la venta; reúne la venta, sus ajustes y reintegros, los medios de pago, la mesa, el empleado y la configuración |

La plantilla es una función pura, de los datos a los bytes, para probarla sin la impresora.

### Página de códigos

Se usa la PC858 (Europa occidental con €), seleccionada con `ESC t n`. El número `n` depende del firmware: por defecto 19, y se puede cambiar en cada PC desde `/printer` si la impresión de prueba, que imprime `áéíóú ñÑ ü ¿¡ °`, sale mal.

## Preparación de la PC de caja

WebUSB necesita que ningún driver del sistema ocupe la impresora. Se documenta en [`docs/impresora.md`](../../impresora.md), que vale también para Fedora:

| Sistema | Pasos |
|---|---|
| Debian | Regla udev que da permiso al usuario sobre el dispositivo (por VID:PID) y quitar el módulo `usblp` (`blacklist usblp`), que la ocupa |
| Windows 10 | Asignar el driver WinUSB a la impresora con Zadig. A partir de ahí, la impresora deja de verse como impresora de Windows |

## Etapas

### Etapa 1: codificador y plantilla

- [x] Codificador ESC/POS y plantilla del ticket de venta.
- [x] Prueba mínima de la plantilla: columnas, cortes de línea, importes negativos y omisión de lo no confirmado.

**Hecho cuando:** la prueba de la plantilla pasa con una venta con descuento, una anulación, una cortesía y un reintegro.

### Etapa 2: vinculación e impresión de prueba

- [x] Servicio WebUSB, opciones de la PC y página `/printer` en el menú, para ADMIN y CASHIER.
- [x] Impresión de prueba y apertura del cajón de prueba.
- [ ] Validación con la XP-V320N real.
- [x] `docs/impresora.md` con la preparación de Debian y Windows.

**Hecho cuando:** con la XP-V320N real se vincula, la impresión de prueba sale con los acentos correctos y cortada, y el cajón se abre. Queda confirmado el número de la tabla de caracteres por defecto.

### Etapa 3: ticket de venta

- [ ] Botón **Imprimir ticket** en la venta completada, avisos de RU-10-04 y apertura del cajón de RU-10-06.

**Hecho cuando:** en una venta completada con descuento, una anulación, una cortesía y un reintegro en efectivo, el ticket impreso coincide con el modelo, y el cajón se abre. Con la impresora desconectada, el aviso lleva a `/printer` y la venta no cambia.
