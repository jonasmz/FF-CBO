# SPEC-09: Anulaciones, cortesías y reintegros

**Depende de:** 08 · **Hito:** H5
**Tablas:** `sale_adjustments`, `sale_refunds`, `sale_refund_items`, `sale_refund_payments`

## Objetivo

Corregir ventas con aprobación de un administrador, reflejando el efecto en caja y stock sin borrar historia.

## Alcance

Incluye anulaciones de producto, cortesías, reintegros y el arqueo completo.
No incluye notas de crédito fiscales ni saldo a favor del cliente.

## Reglas de negocio

### Generales

| ID | Regla |
|---|---|
| RN-09-01 | Estados: `PENDING` → `CONFIRMED` o `CANCELLED`; los finales no cambian |
| RN-09-02 | Lo define la configuración (RN-03-08). Con aprobación: ADMIN y CASHIER solicitan, solo ADMIN confirma (403 `*.confirm_not_allowed`). Sin aprobación: la solicitud se confirma en la misma transacción (un reintegro recibe sus devoluciones en `payments`), y las pendientes que queden las confirma ADMIN o CASHIER. Siempre se auditan la solicitud y la confirmación, con quién las hizo |
| RN-09-03 | Cancelar una solicitud: ADMIN, o quien la creó |
| RN-09-04 | El motivo es obligatorio |
| RN-09-05 | Los límites se validan al confirmar, no solo al solicitar |
| RN-09-06 | Confirmar sobre una venta completada exige caja abierta |

### Ajustes (anulación y cortesía)

| ID | Regla |
|---|---|
| RN-09-07 | `PRODUCT_VOID` exige línea y cantidad |
| RN-09-08 | `COURTESY` puede ser de una línea (con cantidad) o de la venta (sin línea), y nunca repone stock |
| RN-09-09 | La cantidad anulada, cortesía y reintegrada de una línea no supera la vendida |
| RN-09-10 | El importe de línea lo calcula el sistema, descontando la parte proporcional del descuento (S-07, confirmado) |
| RN-09-11 | Los ajustes confirmados no superan el total de la venta |
| RN-09-12 | Se solicitan sobre ventas `OPEN` o `COMPLETED`, nunca `CANCELLED` |
| RN-09-13 | En una venta completada, el ajuste no supera el saldo pendiente (S-08, confirmado) |
| RN-09-14 | En una venta abierta, no puede dejar el neto por debajo de lo cobrado |

Mientras la venta está abierta, el sistema recalcula el importe de sus ajustes si cambian los descuentos. El importe queda fijo al crear el asiento.

La cortesía de una venta completa iguala el neto pendiente, y la venta puede completarse porque `total_amount` sigue siendo mayor que 0. Ese importe es el saldo pendiente al solicitarla; no se indica en la solicitud.

Los límites solo cuentan los ajustes confirmados: las solicitudes pendientes no reservan cantidad ni saldo. Una línea con ajustes, en cualquier estado, no se puede quitar.

### Cálculo de importes

- La confirmación recalcula el importe con la venta tal como está; una cortesía de la venta toma el saldo de ese momento. Las solicitudes pendientes se actualizan cuando cambian las líneas, los descuentos, los cobros o los ajustes.
- El ajuste que completa la cantidad de una línea toma el resto exacto de su neto. Si los netos redondeados superan el total por unos centavos, el último ajuste toma lo que quede.
- En una venta abierta, los ajustes de línea confirmados se recalculan al cambiar líneas o descuentos. Una cortesía de la venta confirmada no crece al cambiar las líneas: solo se reduce si no entra. Al cambiar los descuentos de una venta sin saldo, la última cortesía sigue cubriéndola.
- Se rechaza un cambio que deje la cantidad de una línea por debajo de la ya ajustada, o el total sin cubrir los ajustes confirmados y lo cobrado (RN-09-14). Quitar un descuento siempre es posible.

### Efectos según el momento

| Momento de confirmación | Caja | Stock |
|---|---|---|
| Venta abierta | Asiento al completar | Anulación con reposición: no se consume. Sin reposición o cortesía: se consume |
| Venta completada | Asiento al confirmar | Anulación con reposición: movimientos `RETURN`. En otro caso, sin movimiento |
| Venta que se cancela | Sin asientos | Sin consumo; los ajustes pendientes pasan a `CANCELLED` |

Una solicitud todavía pendiente al completar no afecta ese cierre; si se confirma después, sigue las reglas de venta completada, incluida RN-09-13.

El consumo al completar es: `(cantidad vendida − cantidad anulada con reposición confirmada) × quantity_required`. Si da 0, no se crea movimiento.

### Reintegros

| ID | Regla |
|---|---|
| RN-09-15 | Solo sobre ventas `COMPLETED` |
| RN-09-16 | Tiene al menos una línea; su total es la suma de ellas |
| RN-09-17 | Las líneas pertenecen a la venta y respetan RN-09-09 |
| RN-09-18 | El importe unitario no supera el precio unitario de la línea neto de descuentos |
| RN-09-19 | El total no supera lo cobrado menos lo ya reintegrado, sin tope por medio de pago (S-10, confirmado) |
| RN-09-20 | Confirmar registra las devoluciones, por cualquier medio activo, cuya suma iguala el total (S-09 y S-10, confirmados) |
| RN-09-21 | Una devolución en efectivo no puede dejar el efectivo esperado en negativo |
| RN-09-22 | Confirmar crea un asiento `REFUND` negativo |
| RN-09-23 | Las líneas con reposición crean movimientos `RETURN` |

Los límites de un reintegro se validan al solicitar y al confirmar, y solo cuentan lo confirmado. Cada línea indica cantidad, importe unitario y si repone stock; una misma línea de venta puede repetirse y sus cantidades se suman. La cantidad ya reintegrada tampoco se puede anular ni bonificar (RN-09-09). El importe unitario máximo es `precio unitario × total / subtotal`, redondeado a dos decimales.

### Reposición de stock

La cantidad devuelta se calcula desde los movimientos `SALE` originales, nunca desde la receta actual:

```
retorno por ingrediente = consumo original × (cantidad repuesta / cantidad consumida de la línea)
```

Se redondea a 4 decimales y el acumulado de retornos no supera el consumo original. Si la línea no consumió stock, no hay retorno.

El saldo pendiente de una venta es `total_amount − ajustes confirmados − cobros`. Un reintegro devuelve dinero y no reabre el saldo.

### Resumen de sesión

Se consulta con la sesión abierta o cerrada; si no existe, 404 `cash.session_not_found`. Se calcula con la sesión bloqueada, para que sus totales cuadren entre sí.

| Campo | Contenido |
|---|---|
| `session` | Datos de la sesión, con su cierre si lo tiene |
| `paymentMethods` | Cobros, devoluciones y neto de cada medio con actividad en la sesión, por nombre |
| `manualMovements` | Ingresos, egresos (negativo) y neto |
| `cash` | Apertura, cobros y devoluciones que afectan el efectivo, neto manual y efectivo esperado |
| `salesResult` | Suma con signo de los asientos `SALE`, `PRODUCT_VOID`, `COURTESY` y `REFUND`, y su neto |

El efectivo y el resultado de ventas no tienen por qué coincidir: una venta puede cobrarse en una sesión y completarse en otra, o quedar con saldo.

## Diseño

| Capa | Elementos |
|---|---|
| Domain | `SaleAdjustment`, `Refund`, límites por línea, prorrateo de descuentos, cálculo de retornos |
| Application | Solicitar, confirmar, cancelar y consultar; ampliar completar y cancelar venta |
| Puertos | `IAdjustmentRepository`, `IRefundRepository`, `ICashLedger`, `IStockLedger` |
| Infrastructure | Bloqueo de la venta al confirmar; ampliación de `ICashFlowQuery` con devoluciones |

**Auditoría:** `adjustments.requested`, `adjustments.confirmed`, `adjustments.cancelled`, `refunds.requested`, `refunds.confirmed`, `refunds.cancelled`.

## Persistencia

- Tablas y restricciones según la referencia, con claves foráneas compuestas por `sale_id`.
- `cash_register_entries`: columnas `sale_adjustment_id` y `sale_refund_id`, ramas restantes, clave foránea compuesta `(sale_adjustment_id, entry_type)` e índices únicos.
- `stock_movements`: columnas `sale_adjustment_id` y `sale_refund_item_id`, rama `RETURN`, claves foráneas e índices.
- Riesgo: la clave compuesta une propiedades de enumerados distintos y una parte nula. Si EF Core no la modela, se define con SQL en la migración.

## API

| Método y ruta | Acceso |
|---|---|
| `GET /api/v1/adjustments` (filtros `status` y `saleId`) | ADMIN, CASHIER |
| `POST /api/v1/sales/{saleId}/adjustments` | ADMIN, CASHIER |
| `POST /api/v1/adjustments/{id}/confirm` | ADMIN; también CASHIER sin aprobación (RN-09-02) |
| `POST /api/v1/adjustments/{id}/cancel` | ADMIN o creador |
| `GET /api/v1/refunds` (filtros `status` y `saleId`), `GET /api/v1/refunds/{id}` | ADMIN, CASHIER |
| `POST /api/v1/sales/{saleId}/refunds` | ADMIN, CASHIER |
| `POST /api/v1/refunds/{id}/confirm` (incluye devoluciones) | ADMIN; también CASHIER sin aprobación (RN-09-02) |
| `POST /api/v1/refunds/{id}/cancel` | ADMIN o creador |
| `GET /api/v1/cash-sessions/{id}/summary` | ADMIN |

Los filtros de los listados son opcionales y se combinan. `status` admite `PENDING`, `CONFIRMED` o `CANCELLED`, sin distinguir mayúsculas; otro valor devuelve 400 (`adjustments.invalid_status` o `refunds.invalid_status`). Un `saleId` sin resultados, exista o no la venta, devuelve una lista vacía.

## Etapas

### Etapa 1: solicitud de ajustes

- [x] Dominio, migración, solicitud, cancelación y consulta.

**Hecho cuando:** CASHIER solicita, recibe 403 al confirmar y los límites por línea se rechazan.

### Etapa 2: confirmación e integración con la venta

- [x] Ampliación del libro de caja y del stock.
- [x] Confirmación y cambios en completar y cancelar venta.

**Hecho cuando:** se cumple la tabla de efectos completa y no hay asientos duplicados.

### Etapa 3: reintegros

- [x] Dominio, migración, solicitud, confirmación, devoluciones y retornos.
- [x] Devoluciones en el efectivo esperado, necesarias para RN-09-21.
- [x] `affectsCashBalance` no cambia en un medio de pago con devoluciones (RN-07-09).

**Hecho cuando:** los reintegros sucesivos no superan lo cobrado y los retornos parciales no superan el consumo.

### Etapa 4: arqueo completo y resultado de ventas

- [x] Resumen de sesión: totales por medio de pago, movimientos manuales y resultado de ventas (`SALE`, `PRODUCT_VOID`, `COURTESY`, `REFUND`).

**Hecho cuando:** un escenario con ventas, anulación, cortesía, reintegro y movimientos manuales cuadra en efectivo y en resultado.

## Criterios de aceptación

- Las 33 tablas migradas coinciden con la referencia y sus diferencias aprobadas.
- Ninguna combinación de ajustes y reintegros supera lo vendido o lo cobrado.
