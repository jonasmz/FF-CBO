# Buffet MVP: resumen del esquema (v1.1)

Fuente: [`buffet_mvp_postgres.sql`](buffet_mvp_postgres.sql). Ante cualquier diferencia, manda el script.

## 1. Visión general

Modelo de persistencia para **PostgreSQL 17+** de un único restaurante, sin sucursales. Tiene **27 tablas** y cubre ventas de mesa y directas, caja, inventario con recetas, compras, autenticación y auditoría.

La base garantiza persistencia e integridad. No hay triggers, funciones ni procedimientos: la lógica de dominio reside en el backend .NET. El script se ejecuta sobre una base de datos vacía.

## 2. Tablas por área

| Área | Tabla | Propósito |
|---|---|---|
| **Administración** | `restaurant_settings` | Configuración, con fila única (`id = 1`) y moneda `ARS` por defecto |
| | `employees` | Personal, con código único opcional |
| **Seguridad** | `users` | Acceso con rol `ADMIN` o `CASHIER`, vinculable 1:1 a un empleado |
| | `refresh_tokens` | Rotación de tokens por familia (`family_id`, `replaced_by_token_id`) |
| | `password_reset_tokens` | Recuperación de contraseña |
| | `audit_events` | Auditoría con valores anteriores y nuevos en `JSONB` |
| **Catálogo** | `categories` | Categorías del menú |
| | `menu_items` | Productos con precio, SKU opcional y disponibilidad |
| | `ingredients` | Insumos con unidad base, costo y saldo de stock |
| | `recipe_items` | Cantidad de cada ingrediente por producto |
| | `dining_tables` | Mesas con número y capacidad |
| **Caja** | `cash_register_sessions` | Apertura, cierre y arqueo |
| | `payment_methods` | Medios de pago; `affects_cash_balance` indica si mueven efectivo |
| | `cash_register_entries` | Libro de caja: ventas, reversas y movimientos manuales |
| **Ventas** | `discounts` | Descuentos porcentuales o de importe fijo, con vigencia |
| | `sales` | Cabecera de venta |
| | `sale_items` | Líneas, con copia histórica de nombre y precio |
| | `sale_discounts` | Descuentos aplicados a cada venta |
| | `sale_payments` | Cobros; admite varios por venta |
| **Reversas** | `sale_adjustments` | Anulaciones de producto y cortesías |
| | `sale_refunds` | Cabecera de reintegro |
| | `sale_refund_items` | Líneas reintegradas, con opción de reponer stock |
| | `sale_refund_payments` | Medios usados para devolver el dinero |
| **Compras** | `suppliers` | Proveedores |
| | `purchase_orders` | Órdenes de compra |
| | `purchase_order_items` | Detalle por ingrediente |
| **Inventario** | `stock_movements` | Movimientos con cantidad firmada y trazabilidad al origen |

## 3. Relaciones principales

```
categories ─< menu_items ─< recipe_items >─ ingredients ─< stock_movements
                  │                              │
dining_tables ─< sales ─< sale_items             └─< purchase_order_items >─ purchase_orders >─ suppliers
                  ├─< sale_discounts >─ discounts
                  ├─< sale_payments >─ payment_methods
                  ├─< sale_adjustments
                  └─< sale_refunds ─< sale_refund_items
                                   └─< sale_refund_payments >─ payment_methods

cash_register_sessions ─< cash_register_entries ─> sales | sale_adjustments | sale_refunds
cash_register_sessions ─< sale_payments, sale_refund_payments
```

- `sale_items` también referencia a `menu_items`.
- `sales` referencia opcionalmente a un empleado y siempre al usuario que la creó.
- Las claves foráneas usan `ON DELETE RESTRICT`, salvo `audit_events.user_id`, que usa `SET NULL`.

## 4. Estados y tipos

| Entidad | Valores |
|---|---|
| Sesión de caja | `OPEN`, `CLOSED` |
| Venta (estado) | `OPEN`, `COMPLETED`, `CANCELLED` |
| Venta (tipo) | `TABLE`, `DIRECT` |
| Ajuste y reintegro | `PENDING`, `CONFIRMED`, `CANCELLED` |
| Tipo de ajuste | `PRODUCT_VOID`, `COURTESY` |
| Orden de compra | `DRAFT`, `ORDERED`, `RECEIVED`, `CANCELLED` |

### Asientos de caja

| `entry_type` | Signo | Referencia obligatoria |
|---|---|---|
| `SALE` | Positivo | `sale_id` |
| `PRODUCT_VOID` | Negativo | `sale_adjustment_id` |
| `COURTESY` | Negativo | `sale_adjustment_id` |
| `REFUND` | Negativo | `sale_refund_id` |
| `CASH_IN` | Positivo | Ninguna; exige `description` |
| `CASH_OUT` | Negativo | Ninguna; exige `description` |

### Movimientos de stock

| `movement_type` | Signo | Origen |
|---|---|---|
| `PURCHASE` | Positivo | `purchase_order_item_id` |
| `SALE` | Negativo | `sale_item_id` |
| `RETURN` | Positivo | `sale_adjustment_id` o `sale_refund_item_id` (solo uno) |
| `WASTE` | Negativo | Ninguno |
| `ADJUSTMENT` | Cualquiera | Ninguno |

Ningún movimiento puede tener cantidad 0.

## 5. Reglas que garantiza la base

**Unicidad**

- Una sola caja abierta y una sola venta abierta por mesa.
- Email de usuario, nombre de categoría y nombre de ingrediente únicos sin distinguir mayúsculas.
- Un ingrediente por receta de cada producto.
- Un asiento de caja por venta, ajuste o reintegro.
- Un consumo de stock por línea de venta e ingrediente.
- Una entrada de stock por línea de compra.

**Coherencia entre tablas**

- La línea de un ajuste o reintegro pertenece a la misma venta.
- El tipo del asiento de caja coincide con el tipo del ajuste.
- El ingrediente de una entrada por compra coincide con el de la línea de compra.

**Importes y ciclos de vida**

- Las ventas `TABLE` exigen mesa y las `DIRECT` la prohíben.
- `total_amount = subtotal_amount - discount_amount`, y una venta completada requiere total mayor que 0.
- Un descuento porcentual es mayor que 0 y menor que 100.
- El cierre de caja exige todos los datos del arqueo, con `diferencia = contado - esperado`.
- Los importes esperado y contado no pueden ser negativos.
- El stock puede ser negativo.

## 6. Reglas del backend .NET

La base **no** aplica estas reglas.

### Ventas y caja

- `total_amount` incluye los productos anulados y las cortesías. Su efecto se refleja con asientos negativos.
- Al completar una venta, en la misma transacción: asiento `SALE`, asientos de los ajustes confirmados, consumo de stock y actualización de `ingredients.stock_quantity`.
- Un ajuste confirmado después de completar la venta genera su asiento al confirmarse.
- Una venta cancelada no genera asientos.
- Una venta puede completarse sin pagos.
- Una venta completa se bonifica con una cortesía. Se deben rechazar los descuentos fijos que dejen el total en 0.
- Saldo a cobrar = `total_amount` − ajustes confirmados − pagos. Los reintegros se tratan aparte, como devolución de lo cobrado.
- Efectivo esperado = apertura + cobros en efectivo − devoluciones en efectivo + suma firmada de `CASH_IN` y `CASH_OUT`.
- El resultado de ventas suma `SALE`, `PRODUCT_VOID`, `COURTESY` y `REFUND`; excluye `CASH_IN` y `CASH_OUT`.

### Inventario y compras

- El stock se consume al completar la venta, con la receta vigente: un movimiento `SALE` por línea e ingrediente.
- Cantidad consumida = (cantidad vendida − cantidad anulada con reposición) × `quantity_required`. Si da 0, no se genera movimiento.
- Las cantidades anuladas sin reposición y las cortesías sí consumen stock.
- Una anulación con reposición posterior a completar la venta genera movimientos `RETURN`.
- Las reposiciones se calculan desde los movimientos originales, no desde la receta actual.
- Una venta cancelada no consume stock; lo ya preparado se registra como `WASTE`.
- Un producto sin receta no mueve stock.
- Cada orden de compra se recibe completa y una sola vez. Las correcciones se registran como `ADJUSTMENT`.
- Todo movimiento actualiza `stock_quantity` en la misma transacción.

### Validaciones y mantenimiento

- Impedir que se anule, reintegre o devuelva más de lo vendido o cobrado.
- Calcular y validar los totales de líneas, ventas, compras y reintegros.
- Impedir registros en una caja cerrada.
- Impedir egresos que dejen el efectivo esperado en negativo, porque la caja no podría cerrarse.
- Recortar espacios en los nombres: `"Pan"` y `"Pan "` se aceptan como distintos.
- Mantener `updated_at`.
- Cargar los datos iniciales: configuración, medios de pago y usuario administrador.

## 7. Fuera del alcance del MVP

- Discriminación de impuestos y facturación fiscal: los precios son finales.
- Registro del vuelto: `sale_payments.amount` es lo aplicado a la venta.
- Versionado de recetas.
- Recepción parcial de compras.
- Múltiples restaurantes o sucursales.

## 8. Cambios respecto de la v1.0

| Tema | Cambio |
|---|---|
| Ajustes y reintegros | Claves foráneas compuestas con `sale_id`; nueva columna `sale_refund_items.sale_id` |
| Asientos de ajustes | Clave foránea compuesta que obliga a coincidir el tipo |
| Caja | Nuevos tipos `CASH_IN` y `CASH_OUT` |
| Descuentos | El porcentaje pasa de `<= 100` a `< 100` |
| Compras | Entrada de stock única por línea y con el mismo ingrediente |
| Nombres | Unicidad sin distinguir mayúsculas en categorías e ingredientes |
| Documentación | Reglas de negocio agregadas al encabezado y a los comentarios |
