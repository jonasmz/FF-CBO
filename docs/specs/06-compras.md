# SPEC-06: Proveedores y compras

**Depende de:** 05 · **Hito:** H3 · **Tablas:** `suppliers`, `purchase_orders`, `purchase_order_items`

## Objetivo

Registrar órdenes de compra y reflejar su recepción en el stock.

## Alcance

Incluye proveedores, órdenes y recepción total. No incluye recepción parcial, cuentas a pagar ni pagos a proveedores.

Un pago a proveedor en efectivo se registra por separado como `CASH_OUT` (spec 07), sin vínculo con la orden.

## Reglas de negocio

| ID | Regla |
|---|---|
| RN-06-01 | Estados: `DRAFT` → `ORDERED` → `RECEIVED`; `CANCELLED` desde `DRAFT` u `ORDERED` |
| RN-06-02 | Solo una orden `DRAFT` admite cambios en cabecera y líneas |
| RN-06-03 | Para pasar a `ORDERED` necesita al menos una línea y un proveedor activo |
| RN-06-04 | Cantidad mayor que 0 y precio mayor o igual que 0, en la unidad base del ingrediente |
| RN-06-05 | Total de línea = cantidad × precio, redondeado a 2 decimales; total de orden = suma de líneas |
| RN-06-06 | El número de orden es opcional y único |
| RN-06-07 | Solo una orden `ORDERED` puede recibirse, completa y una sola vez |
| RN-06-08 | La recepción crea un movimiento `PURCHASE` por línea, con su costo, y actualiza el stock |
| RN-06-09 | La recepción actualiza el costo del ingrediente con el precio de compra (S-03) |
| RN-06-10 | Una recepción errónea se corrige con un `ADJUSTMENT` |
| RN-06-11 | La unidad base de un ingrediente no cambia mientras figure en una orden `DRAFT` u `ORDERED` (422 `ingredients.base_unit_locked`); amplía RN-05-02 |
| RN-06-12 | Una orden `ORDERED` se recibe aunque alguno de sus ingredientes se haya desactivado después de pedirla; excepción a RN-05-12 |

Si una orden repite un ingrediente, el costo final es el de la línea de mayor `id`.

El proveedor se crea activo; solo `name` es obligatorio y puede repetirse, y `contactName`, `phone`, `email` y `address` son opcionales. Los textos se recortan y un opcional vacío queda sin valor, salvo `email`, que si se envía debe ser un correo válido. `PUT` reemplaza sus datos y estado (`isActive`) con la versión leída: si cambió responde 409 `suppliers.modified`; si no existe, 404 `suppliers.not_found`. No se elimina. El listado incluye los inactivos, se pagina y se ordena por nombre. El alta, la edición y la desactivación se auditan con `purchases.supplier_changed`; guardar sin cambios no genera evento.

La orden se crea en `DRAFT`, a nombre del usuario, con `supplierId` e `items` (`ingredientId`, `quantity`, `unitPrice`) obligatorios; `items` puede estar vacío. `orderNumber` (hasta 50 caracteres) y `notes` (hasta 1000) son opcionales, y sin `orderDate` toma la fecha de hoy en la zona horaria del restaurante. Cantidades y precios se redondean a cuatro decimales y cada total de línea a dos (S-01); un total de línea u orden fuera de `NUMERIC(14,2)` responde 422 `purchase_orders.amount_out_of_range`. Las líneas conservan el orden enviado y pueden repetir ingrediente.

Un proveedor o ingrediente inexistente responde 404; un ingrediente inactivo, 422 `ingredients.inactive`, al crear, editar o pedir (RN-05-12); un número repetido, 409 `purchase_orders.number_taken`. Un borrador admite un proveedor inactivo: se rechaza al pedir, con 422 `suppliers.inactive`. Pedir una orden sin líneas responde 422 `purchase_orders.empty`.

`PUT` reemplaza cabecera y líneas con la versión leída, y exige `orderDate`: si cambió responde 409 `purchase_orders.modified`; fuera de `DRAFT`, 409 `purchase_orders.not_draft`. Las líneas reemplazadas reciben identificadores nuevos; repetir el contenido actual no cambia nada. `order` y `cancel` no reciben cuerpo; desde un estado que no lo permite responden 409 `purchase_orders.invalid_transition`. El listado se pagina, va de la fecha más reciente a la más antigua y no incluye las líneas; la consulta por identificador, sí. Editar un borrador no genera evento de auditoría: `purchases.ordered` registra el contenido que se pidió.

`receive` no recibe cuerpo y devuelve la orden con sus líneas; desde un estado distinto de `ORDERED` responde 409 `purchase_orders.invalid_transition`. De dos recepciones simultáneas entra una sola y la otra responde 409. Cada movimiento queda a nombre del usuario y de su empleado vinculado, sin motivo. Un saldo fuera de rango responde 422 `ingredients.stock_out_of_range`. `purchases.received` registra la orden y el stock y el costo de sus ingredientes, antes y después.

## Diseño

| Capa | Elementos |
|---|---|
| Domain | `Supplier`, `PurchaseOrder` (agregado con líneas y estados) |
| Application | Gestión de proveedores; crear, editar, ordenar, recibir y cancelar |
| Puertos | `ISupplierRepository`, `IPurchaseOrderRepository`, `IStockLedger`, `IIngredientRepository`, `IRestaurantCalendar` |
| Infrastructure | Mapeos y repositorios |

**Auditoría:** `purchases.supplier_changed`, `purchases.created`, `purchases.ordered`, `purchases.received`, `purchases.cancelled`.

## Persistencia

- Tablas y restricciones según la referencia, incluida `uq_purchase_order_items_id_ingredient`.
- En `stock_movements`: columna `purchase_order_item_id`, rama `PURCHASE` de `ck_stock_movements_source`, clave foránea compuesta `(purchase_order_item_id, ingredient_id)` e índice único `ux_stock_movements_purchase_item`.

## API

| Método y ruta | Acceso |
|---|---|
| `GET /api/v1/suppliers`, `POST /api/v1/suppliers` | ADMIN |
| `PUT /api/v1/suppliers/{id}` | ADMIN |
| `GET /api/v1/purchase-orders`, `GET /api/v1/purchase-orders/{id}` | ADMIN |
| `POST /api/v1/purchase-orders` | ADMIN |
| `PUT /api/v1/purchase-orders/{id}` (cabecera y líneas) | ADMIN |
| `POST /api/v1/purchase-orders/{id}/order` | ADMIN |
| `POST /api/v1/purchase-orders/{id}/receive` | ADMIN |
| `POST /api/v1/purchase-orders/{id}/cancel` | ADMIN |

## Etapas

### Etapa 1: proveedores

- [x] Dominio, migración, casos de uso y endpoints.

**Hecho cuando:** se administran proveedores y se desactivan sin eliminarlos.

### Etapa 2: órdenes de compra

- [x] Agregado, totales, transiciones, migración y endpoints.

**Hecho cuando:** las transiciones no permitidas devuelven 409.

### Etapa 3: recepción

- [x] Ampliación de `stock_movements`.
- [x] Caso de uso transaccional de recepción.
- [x] La unidad base no cambia si el ingrediente está en una orden `DRAFT` u `ORDERED` (RN-06-11).

**Hecho cuando:** recibir una orden ingresa el stock y un segundo intento devuelve 409.

## Criterios de aceptación

- Un fallo en cualquier línea revierte toda la recepción.
