# SPEC-F06: Anulaciones, cortesías y reintegros

**Depende de:** F05 · **Hito:** W4 · **Backend:** [spec 09](../../specs/09-anulaciones-reintegros.md)
**Endpoints:** `/adjustments*`, `/sales/{saleId}/adjustments`, `/refunds*`, `/sales/{saleId}/refunds` · **Cambio de API:** API-02

## Objetivo

Solicitar correcciones desde la venta y que ADMIN las confirme, viendo su efecto.

## Pantallas

| Lugar | Contenido |
|---|---|
| Venta (`/sales/{id}`) | Sus ajustes y reintegros, y las acciones de solicitar |
| `/reversals` | Bandeja con pestañas de ajustes y reintegros, filtro por estado, confirmar y cancelar |

## Reglas

| ID | Regla |
|---|---|
| RU-06-01 | Anulación: línea y cantidad, con opción de reponer stock. Cortesía: una línea con cantidad, o la venta completa; nunca repone |
| RU-06-02 | Ajustes solo en ventas abiertas o completadas; reintegros solo en completadas |
| RU-06-03 | El motivo es obligatorio |
| RU-06-04 | El importe de un ajuste lo calcula la API: se muestra después de solicitarlo |
| RU-06-05 | Cada línea muestra lo vendido y lo ya anulado, bonificado o reintegrado (confirmado) |
| RU-06-06 | El reintegro propone el importe unitario `precio × total / subtotal`, a dos decimales, como máximo editable |
| RU-06-07 | Con aprobación (configuración del restaurante), solo ADMIN ve Confirmar; sin ella se confirma al registrar desde la venta (el reintegro pide ahí las devoluciones) y las pendientes las confirma ADMIN o CASHIER. Cancelar: ADMIN o quien solicitó |
| RU-06-08 | Confirmar un reintegro pide las devoluciones por medios activos; la suma debe igualar el total para habilitar el botón |
| RU-06-09 | Si la venta está completada y no hay caja abierta, se avisa antes de confirmar |
| RU-06-10 | Una línea con ajustes, en cualquier estado, no ofrece quitarse |
| RU-06-11 | La bandeja muestra venta, mesa, producto, cantidad, importe, motivo y fecha; ADMIN ve además el correo de quien solicitó |
| RU-06-12 | Con anulaciones o cortesías confirmadas, la venta muestra el total, lo que restan y el total neto (cobrado más saldo). La barra inferior y la confirmación de completar usan el neto |

## Diseño

| Área | Elementos |
|---|---|
| `features/reversals` | Servicios de ajustes y reintegros, diálogos de confirmación, bandeja |
| `features/sales` | Sección de correcciones en la venta y diálogos de solicitud |

## Etapas

### Etapa 1: filtros en la API

- [x] **API-02:** `saleId` en `GET /adjustments` y `GET /refunds`; `status` en `GET /refunds`, con el mismo criterio y error que en ajustes; actualizar la spec 09.
- [x] Verificación `FX-06-01`.

**Hecho cuando (FX-06-01):** `reversas`. Verificación: los ajustes de V3 son 1 y los de V1, ninguno; los reintegros de V2 son 1; `status=PENDING` devuelve 1 y `status=CONFIRMED`, ninguno.

### Etapa 2: solicitar ajustes

- [x] Sección en la venta, solicitud y cancelación. Lo reintegrado por línea (RU-06-05) y la lista de reintegros se agregan en la etapa 4.
- [x] Verificación `FX-06-02`.

**Hecho cuando (FX-06-02):** `ventas`. `cajero@` solicita anular 1 Gaseosa de V3 con reposición y ve 1500 pendiente, sin opción de confirmar ni de quitar la línea; pedir 3 unidades se rechaza; una cortesía solicitada y cancelada queda cancelada. Verificación: una anulación `PENDING` de 1500 y una cortesía `CANCELLED`.

### Etapa 3: bandeja y confirmación de ajustes

- [x] Bandeja con pendientes primero y confirmación. La bandeja abre filtrada en pendientes; la pestaña de reintegros se agrega en la etapa 4.
- [x] Verificación `FX-06-03`.

**Hecho cuando (FX-06-03):** `reversas`. ADMIN confirma la anulación de V3 y el saldo pasa a 4000; se cobra en efectivo y se completa. Verificación: V3 `COMPLETED`, Gaseosa lata 21 y asientos de venta 5500 y anulación −1500.

### Etapa 4: reintegros

- [x] Solicitud, confirmación con devoluciones y cancelación.
- [x] Prueba del importe máximo y de la suma de devoluciones.
- [x] Verificación `FX-06-04`.

**Hecho cuando (FX-06-04):** continúa FX-06-03. Devoluciones que no suman 2500 no permiten confirmar; se confirma con 2500 en efectivo y se cierra la caja contando 25500. Verificación: diferencia 0, resultado de ventas 20700 y reintegro `CONFIRMED`.

## Criterios de aceptación

- CASHIER nunca ve acciones de confirmar.
- Tras confirmar, la venta, la bandeja y la caja muestran el estado nuevo sin recargar la página.
