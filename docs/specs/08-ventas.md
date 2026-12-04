# SPEC-08: Ventas, descuentos y cobros

**Depende de:** 03, 04, 05, 07 · **Hito:** H4
**Tablas:** `discounts`, `sales`, `sale_items`, `sale_discounts`, `sale_payments`

## Objetivo

Operar ventas de mesa y directas: cargar productos, aplicar descuentos, cobrar y completar, impactando en caja y stock.

## Alcance

Incluye el ciclo de la venta hasta completarla o cancelarla. Anulaciones, cortesías y reintegros van en la spec 09.
No incluye comandas de cocina, división de cuentas, cambio de mesa, impuestos ni vuelto persistido.

## Reglas de negocio

### Venta y líneas

| ID | Regla |
|---|---|
| RN-08-01 | `TABLE` exige una mesa activa; `DIRECT` no admite mesa |
| RN-08-02 | Una mesa tiene como máximo una venta abierta |
| RN-08-03 | El empleado es opcional; si se indica, debe estar activo |
| RN-08-04 | Solo se agregan productos disponibles de categorías activas |
| RN-08-05 | La línea copia nombre y precio del momento; el cliente no envía precios |
| RN-08-06 | Cantidad mayor que 0; total de línea = cantidad × precio, redondeado |
| RN-08-07 | Mientras esté `OPEN`, las líneas se editan y quitan libremente, salvo las que tengan un ajuste (spec 09) |
| RN-08-08 | `total_amount = subtotal_amount − discount_amount`, recalculado por el dominio |
| RN-08-09 | Una venta `COMPLETED` o `CANCELLED` no cambia de líneas ni de descuentos |

La venta se abre vacía, con totales en 0. `TABLE` sin `tableId` responde 400 `sales.table_required` y `DIRECT` con mesa, 400 `sales.table_not_allowed`; una mesa inactiva, 422 `tables.inactive`; una con venta abierta, 409 `sales.table_occupied`. La mesa, el empleado, el producto o la venta inexistentes responden 404.

`PUT /sales/{id}` reemplaza el empleado y las observaciones de una venta abierta; en otro estado, toda edición responde 409 `sales.not_open`. Un empleado inactivo no se asigna (422 `employees.inactive`), pero el que la venta ya tiene se puede conservar.

Cada alta crea una línea, aunque repita el producto; un producto no ofrecido responde 422 `sales.product_not_offered`. La cantidad se redondea a tres decimales. Editar una línea cambia cantidad y observaciones, conserva el precio copiado y se admite aunque el producto haya dejado de ofrecerse. Las observaciones, de venta o de línea, admiten hasta 1000 caracteres.

Los dos `PUT` requieren la versión leída de la venta (409 `sales.modified`); agregar y quitar líneas no, porque cada operación bloquea la venta. Todas devuelven la venta completa. Guardar sin cambios no genera evento, y el cambio de empleado u observaciones no se audita.

La ocupación lista, paginadas y por número, las mesas activas y las inactivas que aún tienen una venta abierta.

### Descuentos

| ID | Regla |
|---|---|
| RN-08-10 | Porcentaje mayor que 0 y menor que 100; importe fijo mayor que 0 |
| RN-08-11 | Solo se aplican descuentos activos y vigentes en la fecha local del restaurante |
| RN-08-12 | Un mismo descuento no se aplica dos veces a una venta |
| RN-08-13 | Cada descuento se calcula sobre el subtotal y se recalcula si cambian las líneas (S-04, confirmado) |
| RN-08-14 | La suma de descuentos debe ser menor que el subtotal; si no, se rechaza la operación |

Si quitar líneas dejara los descuentos iguales o mayores que el subtotal, la operación se rechaza hasta quitar el descuento. La excepción es dejar la venta sin líneas: los descuentos aplicados se eliminan.

La vigencia se valida al aplicar el descuento, con las fechas de inicio y fin opcionales e inclusivas.

El descuento se crea activo, con `name`, `discountType` y `value`; `startDate` y `endDate` son opcionales. El nombre se recorta, admite hasta 100 caracteres y puede repetirse; el valor se redondea a dos decimales antes de validarlo. `PUT` reemplaza sus datos y estado con la versión leída: si cambió responde 409 `discounts.modified`; si no existe, 404 `discounts.not_found`. No se elimina. El listado incluye los inactivos y los no vigentes, se pagina y se ordena por nombre. Guardar sin cambios no genera evento.

`sale_discounts` guarda solo el importe, así que el recálculo usa el valor vigente del descuento: si ADMIN lo cambia, la venta abierta lo toma la próxima vez que cambien sus líneas o descuentos. Desactivarlo o dejarlo vencer no lo quita de la venta.

Aplicar responde 422 `sales.discount_inactive`, `sales.discount_not_current` o `sales.discounts_exceed_subtotal` (incluida una venta sin líneas), y 409 `sales.discount_already_applied`. Un importe que se redondee a 0 se rechaza, tanto al aplicar como al cambiar líneas (422 `sales.discount_without_amount`). Quitar un descuento que la venta no tiene responde 404 `sales.discount_not_applied`.

Quitar un descuento siempre es posible: si con sus valores vigentes los restantes ya no se admitieran, conservan el importe que tenían.

La venta incluye `discounts`, con `discountId`, `name` y `appliedAmount`.

### Cobros

| ID | Regla |
|---|---|
| RN-08-15 | Un cobro exige caja abierta, medio activo e importe mayor que 0 |
| RN-08-16 | Se puede cobrar una venta abierta o completada, hasta el saldo pendiente (S-05, confirmado) |
| RN-08-17 | Se admiten varios cobros y medios por venta |
| RN-08-18 | `amount` es lo aplicado a la venta; el vuelto no se guarda |
| RN-08-19 | Los cobros no se editan ni eliminan |
| RN-08-20 | No se puede reducir una venta abierta por debajo de lo ya cobrado |

Como los cobros no se eliminan, un cobro mal registrado solo se revierte con un reintegro (spec 09).

Un cobro recibe `paymentMethodId`, `amount`, redondeado a dos decimales, y `reference` opcional, recortada y de hasta 255 caracteres. Se registra en la sesión abierta, que el cliente no indica; sin ella responde 409 `cash.session_required`. Medio inexistente: 404 `payment_methods.not_found`; inactivo: 422 `payment_methods.inactive`; venta cancelada: 409 `sales.not_payable`; importe mayor que el saldo: 422 `sales.payment_exceeds_balance`. En efectivo, no puede dejar el esperado de la caja fuera de rango (422 `cash.expected_cash_out_of_range`). No pide la versión de la venta, porque la bloquea, pero la cambia. Bloquea la venta, después la caja y comparte el bloqueo del medio de pago.

RN-08-20 responde 422 `sales.below_paid` al cambiar o quitar líneas (incluida la última) y al aplicar un descuento. Al quitar un descuento, si los restantes con sus valores vigentes dejaran el total por debajo de lo cobrado, conservan el importe que tenían.

La venta incluye `paidAmount`, `balanceAmount` y `payments`.

### Completar y cancelar

| ID | Regla |
|---|---|
| RN-08-21 | Completar exige caja abierta, al menos una línea y total mayor que 0 |
| RN-08-22 | Se puede completar sin cobros |
| RN-08-23 | Completar ocurre una sola vez, en una única transacción |
| RN-08-24 | Una venta con cobros no se puede cancelar (S-06, confirmado) |
| RN-08-25 | Cancelar no genera asientos ni consume stock; se pide motivo |
| RN-08-26 | Una venta completada no se cancela: se corrige con la spec 09 |

### Transacción de completar

1. Bloquear la venta y la sesión de caja abierta.
2. Validar estado, líneas y totales.
3. Marcar `COMPLETED` con `completed_at`.
4. Crear el asiento `SALE` por `total_amount`.
5. Por cada línea con receta, crear un movimiento `SALE` por ingrediente: `−(cantidad × quantity_required)`.
6. Actualizar el stock bloqueando ingredientes en orden de `id`.
7. Registrar la auditoría.

El stock insuficiente no impide la venta. La spec 09 amplía los pasos 4 y 5 con los ajustes.

Completar no lleva cuerpo ni versión, porque bloquea la venta, y devuelve la venta. Una venta ya completada responde 409 `sales.already_completed`; una cancelada, 409 `sales.not_open`; sin caja abierta, 409 `cash.session_required`; sin líneas, 422 `sales.without_items`; con total 0, 422 `sales.total_not_positive`; un consumo o saldo fuera de `NUMERIC(14,4)`, 422 `ingredients.stock_out_of_range`.

El consumo usa la receta vigente, que se bloquea junto con sus ingredientes; se bloquea en este orden: venta, caja, productos e ingredientes. Un ingrediente desactivado que siga en una receta también se consume. Cada movimiento guarda el costo vigente, el usuario que completa y, si tiene, su empleado vinculado, sin motivo. El asiento `SALE` no tiene descripción; la consulta de asientos incluye `saleId`.

La mercadería preparada de una venta cancelada se carga como `WASTE` (spec 05).

Cancelar recibe `reason`, obligatorio, recortado y de hasta 500 caracteres; no pide la versión de la venta, porque la bloquea, ni caja abierta. La venta conserva líneas, descuentos y totales, y deja libre la mesa. Una venta completada responde 409 `sales.already_completed`; una ya cancelada, 409 `sales.not_open`; con cobros, 422 `sales.has_payments`.

### Consultas

`GET /sales` lista las ventas de la abierta más recientemente a la más antigua, paginadas, con sus totales, lo cobrado y el saldo, sin líneas, descuentos ni cobros. Los filtros son opcionales y combinables: `status`, `tableId`, `employeeId`, `withDebt` (`true`: solo las completadas con saldo pendiente, es decir, total menos ajustes confirmados y cobros mayor que cero; con `status` distinto de `COMPLETED` no devuelve nada), `withCourtesy` (`true`: solo las que tienen alguna cortesía confirmada) y `from` (incluido) y `to` (excluido) sobre la fecha de apertura, en ISO 8601; sin zona se toman como UTC. Un estado desconocido responde 400 `sales.invalid_status`; `from` que no sea anterior a `to`, 400 `sales.invalid_date_range`. Filtrar por una mesa o un empleado inexistente devuelve una lista vacía.

## Diseño

| Capa | Elementos |
|---|---|
| Domain | `Sale` (agregado con líneas, descuentos y cobros `Payment`), `Discount`, cálculo de totales, `SaleCompletion` (asientos y consumos) |
| Application | Abrir, editar líneas, aplicar y quitar descuentos, cobrar, completar, cancelar, consultar; gestionar descuentos |
| Puertos | `ISaleRepository`, `IDiscountRepository`, `ICashLedger`, `IStockLedger`, `IRecipeRepository` |
| Infrastructure | Mapeos, bloqueos y ampliación de `ICashFlowQuery` con los cobros |

**Auditoría:** `sales.opened`, `sales.item_added`, `sales.item_changed`, `sales.item_removed`, `sales.discount_applied`, `sales.discount_removed`, `sales.payment_recorded`, `sales.completed`, `sales.cancelled`, `discounts.changed`.

## Persistencia

- Tablas, restricciones e índices según la referencia, incluidos `ux_sales_one_open_per_table` y `uq_sale_items_id_sale`.
- `cash_register_entries`: columna `sale_id`, rama `SALE`, clave foránea e índice `ux_cash_entries_sale`.
- `stock_movements`: columna `sale_item_id`, rama `SALE`, clave foránea, `ix_stock_movements_sale_item` y `ux_stock_movements_sale_item_ingredient`.
- Quitar una línea elimina la fila; el rastro queda en la auditoría.

## API

| Método y ruta | Acceso |
|---|---|
| `GET /api/v1/discounts` | ADMIN, CASHIER |
| `POST /api/v1/discounts`, `PUT /api/v1/discounts/{id}` | ADMIN |
| `GET /api/v1/sales`, `GET /api/v1/sales/{id}` | ADMIN, CASHIER |
| `POST /api/v1/sales` | ADMIN, CASHIER |
| `PUT /api/v1/sales/{id}` (empleado y notas) | ADMIN, CASHIER |
| `POST /api/v1/sales/{id}/items` | ADMIN, CASHIER |
| `PUT`, `DELETE /api/v1/sales/{id}/items/{itemId}` | ADMIN, CASHIER |
| `POST /api/v1/sales/{id}/discounts` | ADMIN, CASHIER |
| `DELETE /api/v1/sales/{id}/discounts/{discountId}` | ADMIN, CASHIER |
| `POST /api/v1/sales/{id}/payments` | ADMIN, CASHIER |
| `POST /api/v1/sales/{id}/complete` | ADMIN, CASHIER |
| `POST /api/v1/sales/{id}/cancel` | ADMIN, CASHIER |
| `GET /api/v1/tables/occupancy` | ADMIN, CASHIER |

La consulta de una venta incluye total, cobrado y saldo.

## Etapas

### Etapa 1: apertura y líneas de venta

- [x] Agregado `Sale`, totales, migración y endpoints.
- [x] Ocupación de mesas.

**Hecho cuando:** se abre una venta, se editan líneas y una segunda venta en la misma mesa devuelve 409.

### Etapa 2: descuentos

- [x] Gestión de descuentos, aplicación, recálculo y migración.

**Hecho cuando:** vigencia, redondeo, combinación y límite del subtotal dan el resultado esperado.

### Etapa 3: cobros

- [x] Registro de cobros, saldo e integración con el arqueo.
- [x] `affectsCashBalance` no cambia en un medio de pago con cobros (RN-07-09).

**Hecho cuando:** un cobro en efectivo modifica el esperado y uno con tarjeta no.

### Etapa 4: completar venta

- [x] Ampliación de caja y stock.
- [x] Caso de uso transaccional.

**Hecho cuando:** completar crea un asiento y los consumos correctos; un segundo intento devuelve 409 sin duplicar nada.

### Etapa 5: cancelación y consultas

- [x] Cancelación y listados por estado, mesa, empleado y fechas.

**Hecho cuando:** cancelar libera la mesa sin tocar caja ni stock.

## Criterios de aceptación

- Jornada completa probada: abrir caja, vender, cobrar, completar y cerrar sin diferencia.
