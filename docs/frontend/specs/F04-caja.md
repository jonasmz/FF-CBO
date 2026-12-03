# SPEC-F04: Caja

**Depende de:** F02 · **Hito:** W3 · **Backend:** specs [07](../../specs/07-caja.md) y [09](../../specs/09-anulaciones-reintegros.md#resumen-de-sesión)
**Endpoints:** `/cash-sessions*`, `/payment-methods`

## Objetivo

Operar la caja del día y permitir a ADMIN revisar el arqueo.

## Reglas

| ID | Regla |
|---|---|
| RU-04-01 | `/cash` muestra la sesión abierta o, si la API responde 404 `cash.no_open_session`, la apertura; ese 404 no es un error en pantalla |
| RU-04-02 | La barra superior indica si la caja está abierta; se actualiza al abrir, cerrar, navegar y volver a la pestaña |
| RU-04-03 | Los movimientos se ingresan en positivo, eligiendo ingreso o egreso, con motivo |
| RU-04-04 | Los asientos muestran tipo, importe con signo, motivo, venta relacionada y hora |
| RU-04-05 | El cierre pide solo lo contado; tras cerrar muestra esperado, contado y diferencia (SF-09) |
| RU-04-06 | El resumen con totales por medio de pago, movimientos, efectivo y resultado de ventas es solo para ADMIN, con la caja abierta o cerrada |
| RU-04-07 | Efectivo y resultado de ventas se presentan separados: no tienen por qué coincidir |
| RU-04-08 | El detalle abre con el resumen de la sesión: ventas, anulaciones, cortesías y reintegros dan el resultado de ventas; los cobros netos de cada medio suman el total cobrado; la diferencia entre ambos se muestra aparte y no es un error de caja (ventas con saldo, cobradas en otra caja o aún abiertas) |

## Diseño

| Área | Elementos |
|---|---|
| `features/cash` | Caja actual, apertura, movimiento, cierre, historial y detalle con resumen |
| `core` | Estado de la caja, compartido con ventas y reversas |

## Etapas

### Etapa 1: apertura y caja actual

- [x] Estado compartido, apertura e indicador.
- [x] Verificación `FX-04-01`.

**Hecho cuando (FX-04-01):** `maestros`. `cajero@` abre con 10000; abrir desde una segunda pestaña informa que ya hay una caja abierta y la muestra. Verificación: una sesión abierta con 10000.

### Etapa 2: movimientos y asientos

- [x] Registro de movimientos y listado paginado.
- [x] Verificación `FX-04-02`.

**Hecho cuando (FX-04-02):** continúa FX-04-01. Ingreso 2000 y egreso 500; un egreso de 999999 y un motivo vacío se rechazan. Verificación: dos asientos y esperado 11500.

### Etapa 3: cierre

- [x] Cierre con confirmación y resultado del arqueo.
- [x] Verificación `FX-04-03`.

**Hecho cuando (FX-04-03):** continúa FX-04-02. Se cierra contando 11400 y se muestra esperado 11500 y diferencia −100; la caja queda cerrada en todas las pestañas. Verificación: esos tres importes.

### Etapa 4: historial y resumen

- [x] Historial, detalle y resumen para ADMIN.
- [x] Verificación `FX-04-04`.

**Hecho cuando (FX-04-04):** `reversas`. El resumen muestra cobros `CASH` 12500 y `DEBIT_CARD` 6700, movimientos netos 1500, efectivo esperado 24000 y resultado de ventas 19200; `cajero@` no accede al historial.

## Criterios de aceptación

- La jornada de apertura, movimientos y cierre se completa en tablet.
