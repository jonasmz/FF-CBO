# SPEC-05: Inventario y recetas

**Depende de:** 03, 04 · **Hito:** H3 · **Tablas:** `ingredients`, `stock_movements`, `recipe_items`

## Objetivo

Llevar el stock mediante movimientos y definir qué consume cada producto.

## Alcance

Incluye ingredientes, mermas, ajustes y recetas. Las entradas por compra van en la spec 06, el consumo por venta en la 08 y las devoluciones en la 09.
No incluye conversión de unidades, versiones de recetas, lotes ni vencimientos.

## Reglas de negocio

| ID | Regla |
|---|---|
| RN-05-01 | El nombre de ingrediente es único sin distinguir mayúsculas y se guarda sin espacios sobrantes |
| RN-05-02 | La unidad base es obligatoria y no cambia si el ingrediente tiene movimientos o recetas |
| RN-05-03 | `stock_quantity` solo cambia mediante un movimiento, en la misma transacción |
| RN-05-04 | El stock puede ser negativo |
| RN-05-05 | Un movimiento no puede ser 0 |
| RN-05-06 | `WASTE` es negativo; `ADJUSTMENT` admite cualquier signo |
| RN-05-07 | Mermas y ajustes exigen motivo y usuario |
| RN-05-08 | Los movimientos no se editan ni eliminan; se corrigen con otro movimiento |
| RN-05-09 | Una receta no repite ingredientes y sus cantidades son mayores que 0, en la unidad base |
| RN-05-10 | La receta se reemplaza completa; no guarda versiones y el cambio se audita |
| RN-05-11 | Un producto sin receta no consume stock |
| RN-05-12 | Un ingrediente inactivo no admite recetas, compras ni movimientos manuales nuevos |

El ingrediente se crea activo y con stock 0, con `name`, `baseUnit` y `unitPrice` obligatorios; el costo se redondea a cuatro decimales (S-01). `PUT` reemplaza sus datos y estado (`name`, `baseUnit`, `unitPrice`, `isActive`) con la versión leída: si cambió responde 409 `ingredients.modified`; un nombre repetido, 409 `ingredients.name_taken`. `stockQuantity` es de solo lectura: si se envía, se ignora. El listado incluye los inactivos, se pagina y se ordena por nombre.

La unidad base no cambia con movimientos registrados ni mientras el ingrediente esté en una receta (422 `ingredients.base_unit_locked`).

La merma recibe `quantity`, positiva, y se guarda en negativo; el ajuste recibe `quantityDelta`, con signo. Ambos exigen `reason` (hasta 500 caracteres) y responden 201 con el movimiento. El movimiento guarda el costo vigente del ingrediente, el usuario y, si tiene, su empleado vinculado. Un ingrediente inactivo responde 422 `ingredients.inactive`; un saldo fuera de `NUMERIC(14,4)`, 422 `ingredients.stock_out_of_range`. Todo movimiento cambia la versión del ingrediente: una edición hecha con la versión anterior responde 409. El historial se pagina, del más reciente al más antiguo.

`PUT` de la receta recibe `items` (`ingredientId`, `quantityRequired`) y reemplaza la receta completa; con `items` vacío la quita. `GET` la devuelve ordenada por ingrediente y vacía si no hay. Las cantidades se redondean a cuatro decimales (S-01). Un producto o ingrediente inexistente responde 404; un ingrediente repetido, 400 `recipes.duplicate_ingredient`; una cantidad no mayor que 0, 400; un ingrediente inactivo, 422 `ingredients.inactive`, aunque ya estuviera en la receta. Repetir la receta actual no genera cambios ni evento. No requiere versión: los reemplazos simultáneos se aplican en orden y queda el último.

El consumo es `cantidad vendida × quantityRequired`, redondeado a cuatro decimales; si da 0, el ingrediente se omite.

## Diseño

| Capa | Elementos |
|---|---|
| Domain | `Ingredient`, `StockMovement`, `Recipe`, `Quantity`; cálculo de consumo según receta |
| Application | Gestión de ingredientes, registrar merma y ajuste, consultar movimientos, definir receta |
| Puertos | `IIngredientRepository`, `IStockLedger`, `IRecipeRepository` |
| Infrastructure | Actualización atómica del saldo con bloqueo de filas ordenado por `id` |

`IStockLedger` es el único camino para mover stock: inserta el movimiento y actualiza el saldo. Las specs 06, 08 y 09 lo reutilizan: `RecordAsync` recibe los movimientos de una operación y bloquea sus ingredientes en orden de `id`; `LockAsync` bloquea uno antes, cuando hay que decidir con sus datos vigentes. `LockManyAsync` bloquea varios, en el mismo orden. Todos exigen una transacción. `IRecipeRepository.LockAsync` bloquea el producto mientras se reemplaza su receta, y la edición de un ingrediente lo bloquea antes de comprobar si su unidad está en uso.

Si el saldo inicial de un ingrediente no es 0, se carga con un `ADJUSTMENT`.

**Auditoría:** `inventory.ingredient_created`, `inventory.ingredient_updated` (incluye activar y desactivar), `inventory.waste_recorded`, `inventory.adjustment_recorded`, `inventory.recipe_changed` (receta anterior y nueva).

## Persistencia

- `ux_ingredients_name_ci` sobre `LOWER(name)`.
- `stock_movements` se crea con las columnas de este módulo (`ingredient_id`, `employee_id`, `user_id`, tipo, cantidad, costo, motivo, fecha).
- `ck_stock_movements_type`, `_sign` y `_nonzero` completos; `ck_stock_movements_source` cubre por ahora `WASTE` y `ADJUSTMENT`.
- Las columnas de origen y las demás ramas de la restricción se agregan en las specs 06, 08 y 09.

## API

| Método y ruta | Acceso |
|---|---|
| `GET /api/v1/ingredients`, `GET /api/v1/ingredients/{id}` | ADMIN |
| `POST /api/v1/ingredients`, `PUT /api/v1/ingredients/{id}` | ADMIN |
| `POST /api/v1/ingredients/{id}/waste` | ADMIN |
| `POST /api/v1/ingredients/{id}/adjustments` | ADMIN |
| `GET /api/v1/ingredients/{id}/movements` | ADMIN |
| `GET /api/v1/menu-items/{id}/recipe` | ADMIN |
| `PUT /api/v1/menu-items/{id}/recipe` | ADMIN |

## Etapas

### Etapa 1: ingredientes

- [x] Dominio, migración, casos de uso y endpoints.

**Hecho cuando:** se administran ingredientes y el saldo no puede editarse directamente.

### Etapa 2: movimientos de stock

- [x] `IStockLedger`, migración y casos de merma y ajuste.
- [x] Historial paginado.
- [x] La unidad base no cambia si el ingrediente tiene movimientos (RN-05-02).

**Hecho cuando:** tras registrar mermas y ajustes, el saldo es igual a la suma de los movimientos.

### Etapa 3: recetas

- [x] Dominio, migración y reemplazo de receta.
- [x] Servicio de cálculo de consumo.
- [x] La unidad base no cambia si el ingrediente está en una receta (RN-05-02).

**Hecho cuando:** pan 1 y carne 150 g para 2 unidades dan consumos de 2 y 300.

## Criterios de aceptación

- Para todo ingrediente, `stock_quantity` equivale a la suma de `quantity_delta`.
