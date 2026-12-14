# SPEC-10: Combos

**Depende de:** 04, 08, 09 · **Hito:** posterior al MVP
**Tablas nuevas:** `combos`, `combo_items`, `sale_combos` · **Cambia:** `sale_items` (columna `sale_combo_id`)

## Objetivo

Vender varios productos juntos con un descuento propio: el combo agrega sus productos a la venta y aplica su descuento, que solo existe dentro del combo.

## Alcance

Incluye la gestión de combos, su uso en la venta y su efecto en anulaciones, cortesías y reintegros.
No incluye combos con opciones a elegir (por ejemplo, "gaseosa a elección"), vigencia por fechas o días. La carta pública muestra los que se ofrecen.

## Reglas de negocio

### Combo

| ID | Regla |
|---|---|
| RN-10-01 | Un combo tiene nombre, descripción opcional, un descuento (porcentaje o importe fijo, como RN-08-10) y sus productos con cantidad |
| RN-10-02 | Lleva al menos dos unidades en total; un producto no se repite: se indica su cantidad |
| RN-10-03 | El descuento del combo no figura entre los descuentos de la venta: solo se usa con el combo |
| RN-10-04 | Un importe fijo debe ser menor que el precio de lista del combo (suma de precio × cantidad de sus productos), al guardarlo y al agregarlo a una venta |
| RN-10-05 | Un combo se ofrece si está activo y todos sus productos se ofrecen (RN-08-04) |
| RN-10-06 | No se elimina: se desactiva |

El nombre se recorta y admite hasta 120 caracteres; la descripción, hasta 500. Las cantidades se redondean a tres decimales y deben ser mayores que 0; el valor del descuento, a dos decimales. Al guardar se aceptan productos que no se ofrezcan: el combo simplemente no se ofrece hasta que vuelvan. `PUT` reemplaza datos, productos y estado con la versión leída (409 `combos.modified`; inexistente, 404 `combos.not_found`). Un importe fijo igual o mayor que el precio de lista responde 422 `combos.discount_exceeds_price`; menos de dos unidades, 422 `combos.too_few_items`; un producto repetido, 422 `combos.duplicate_item`.

El listado se ordena por nombre, se pagina e incluye el precio de lista, el descuento calculado, el precio final y si se ofrece. `offeredOnly=true` devuelve solo los que se ofrecen.

### Combo en la venta

| ID | Regla |
|---|---|
| RN-10-07 | Agregar un combo crea un `sale_combo` con cantidad entera ≥ 1 y una línea por producto, de cantidad = cantidad del producto en el combo × cantidad de combos |
| RN-10-08 | Las líneas copian nombre y precio del momento (RN-08-05); el combo copia nombre, tipo y valor del descuento |
| RN-10-09 | Descuento del combo: porcentaje → total de sus líneas × porcentaje, redondeado; importe fijo → valor × cantidad de combos. Debe ser menor que el total de sus líneas |
| RN-10-10 | Las líneas de un combo no se editan ni se quitan solas (409 `sales.item_in_combo`): se cambia la cantidad del combo o se quita el combo entero |
| RN-10-11 | Cambiar la cantidad del combo recalcula sus líneas y su descuento; quitarlo elimina sus líneas. No se permite si alguna línea tiene un ajuste (RN-08-07) |
| RN-10-12 | Combos y descuentos generales no se combinan: con un descuento aplicado no se agrega un combo, y con un combo no se aplica un descuento (422 `sales.combo_with_discounts`) |
| RN-10-13 | `discount_amount` de la venta = suma de los descuentos de sus combos + los descuentos generales (de los cuales, por RN-10-12, solo hay unos u otros) |

Un combo inexistente responde 404 `combos.not_found` y uno que no está en la venta, 404 `sales.combo_not_found`; una cantidad que no sea un entero mayor que 0, 400 `sales.invalid_combo_quantity`. Cambiar o quitar un combo con ajustes en sus líneas responde 422 `sales.item_has_adjustments`. Agregar un combo que no se ofrece responde 422 `sales.combo_not_offered`; un importe fijo que ya no sea menor que el total de sus líneas, por precios que bajaron, 422 `sales.combo_discount_exceeds`. Cada alta crea un combo nuevo en la venta; la pantalla suma uno al existente si lo hay. Un mismo producto puede estar en un combo y además en una línea suelta, a precio de lista.

La venta incluye `combos`, con `saleComboId`, `comboId`, `name`, `quantity`, `listAmount`, `discountAmount` y `totalAmount`, y cada línea, `saleComboId` (nulo si es suelta).

### Anulaciones, cortesías y reintegros

| ID | Regla |
|---|---|
| RN-10-14 | Se anula, se da en cortesía o se reintegra por producto, también dentro de un combo |
| RN-10-15 | El importe de una línea de combo descuenta la parte proporcional del descuento de su combo (amplía RN-09-10): descuento del combo × total de la línea ÷ total de las líneas del combo |
| RN-10-16 | Las líneas sueltas siguen prorrateando los descuentos generales, como hasta ahora |

Completar no cambia: el asiento es por el total de la venta y el consumo de stock sale de las recetas de cada línea.

## Diseño

| Capa | Elementos |
|---|---|
| Domain | `Combo` y `ComboItem` (catálogo); `SaleCombo` en el agregado `Sale`; cálculo del descuento del combo; `AdjustmentTally` prorratea por combo |
| Application | Gestionar combos y consultarlos; agregar, cambiar y quitar combos de una venta |
| Puertos | `IComboRepository` |
| Infrastructure | Mapeos, migración |

**Auditoría:** `combos.created`, `combos.changed`, `sales.combo_added`, `sales.combo_changed`, `sales.combo_removed`.

## Persistencia

- `combos`: `id`, `name`, `description`, `discount_type`, `discount_value`, `is_active`, `created_at`, `updated_at`, versión.
- `combo_images`: `combo_id`, `content_type`, `content`; `combos.image_updated_at` indica si tiene.
- `combo_items`: `combo_id`, `menu_item_id`, `quantity NUMERIC(12,3)`; clave `(combo_id, menu_item_id)`; productos con `ON DELETE RESTRICT`.
- `sale_combos`: `id`, `sale_id`, `combo_id`, `combo_name`, `quantity INTEGER > 0`, `discount_type`, `discount_value`, `discount_amount NUMERIC(12,2)`, `created_at`; índice por venta.
- `sale_items.sale_combo_id`: nulo o el combo de la misma venta; se elimina con él.

## API

| Método y ruta | Acceso |
|---|---|
| `PUT`, `DELETE /api/v1/combos/{id}/image` | ADMIN. Imagen propia: JPEG, PNG o WebP de hasta 2 MB, como la de un producto |
| `GET /api/v1/public/combos/{id}/image` | Anónimo |
| `GET /api/v1/public/combos` | Anónimo: solo los que se ofrecen, con nombre, descripción, precio de lista, precio final y productos con su imagen |
| `GET /api/v1/combos`, `GET /api/v1/combos/{id}` | ADMIN, CASHIER |
| `POST /api/v1/combos`, `PUT /api/v1/combos/{id}` | ADMIN |
| `POST /api/v1/sales/{id}/combos` (`comboId`, `quantity`) | ADMIN, CASHIER |
| `PUT`, `DELETE /api/v1/sales/{id}/combos/{saleComboId}` | ADMIN, CASHIER |

Como las líneas, agregar, cambiar y quitar un combo bloquean la venta, no piden versión y devuelven la venta completa.

## Etapas

### Etapa 1: combos en el catálogo

- [x] Dominio, migración, gestión, consultas y auditoría.

**Hecho cuando:** se crea un combo, el listado muestra precio de lista, descuento y precio final, y un importe fijo mayor que el precio de lista se rechaza.

### Etapa 2: combos en la venta

- [x] Agregar, cambiar cantidad y quitar; totales; exclusión con descuentos generales.

**Hecho cuando:** dos combos generan sus líneas al doble, el descuento es el esperado, sus líneas no se editan solas y un descuento general se rechaza.

### Etapa 3: reversas y cierre

- [x] Prorrateo por combo en anulaciones, cortesías y reintegros; completar una venta con combos.

**Hecho cuando:** anular un producto de un combo devuelve su parte neta y la venta completa con el asiento y los consumos correctos.

## Pruebas mínimas

- Dominio: descuento del combo (porcentaje redondeado e importe fijo por cantidad) y prorrateo de una línea de combo.
- Integración: un recorrido con combo, cambio de cantidad, anulación de un producto y venta completada.

## Criterios de aceptación

- Una venta con un combo cobra el precio final esperado, y el ticket y los reportes reflejan sus productos.
