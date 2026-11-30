# SPEC-F07: Inventario, recetas y compras

**Depende de:** F03 · **Hito:** W5 · **Backend:** specs [05](../../specs/05-inventario-recetas.md) y [06](../../specs/06-compras.md)
**Endpoints:** `/ingredients*`, `/menu-items/{id}/recipe`, `/suppliers`, `/purchase-orders*`

## Objetivo

Controlar el stock, definir recetas y registrar compras. Solo ADMIN.

## Reglas

| ID | Regla |
|---|---|
| RU-07-01 | El stock es de solo lectura; cambia con merma, ajuste o recepción. Un stock negativo se destaca |
| RU-07-02 | La merma se ingresa en positivo; el ajuste, eligiendo sumar o restar. Ambos exigen motivo |
| RU-07-03 | La receta se edita desde el producto y se guarda completa; muestra la unidad de cada ingrediente y admite quitarla |
| RU-07-04 | La receta no repite ingredientes y ofrece solo ingredientes activos |
| RU-07-05 | Las órdenes muestran su estado y solo las acciones que admite: editar y pedir en `DRAFT`, recibir en `ORDERED`, cancelar en ambos |
| RU-07-06 | El total de línea y de orden en edición es una vista previa; al guardar se muestra el de la API (RU-G-03) |
| RU-07-07 | La recepción advierte que es total, actualiza stock y costos, y no se deshace |
| RU-07-08 | El historial de movimientos muestra tipo, cantidad con signo, costo, motivo y fecha |
| RU-07-09 | El filtro por nombre de ingredientes se aplica en el cliente sobre la lista completa |

## Diseño

| Área | Elementos |
|---|---|
| `features/inventory` | Ingredientes, movimientos, merma, ajuste y editor de receta |
| `features/purchasing` | Proveedores, órdenes, editor de líneas y recepción |

## Etapas

### Etapa 1: ingredientes y movimientos

- [x] Listado, formulario, historial, merma y ajuste.
- [x] Verificación `FX-07-01`.

**Hecho cuando (FX-07-01):** `inventario`. Merma de 2 panes y ajuste de +100 g de queso, con motivo; cambiar la unidad del Pan informa que está bloqueada. Verificación: Pan 68 y Queso 1100.

### Etapa 2: recetas

- [x] Editor de receta desde el producto.
- [x] Verificación `FX-07-02`.

**Hecho cuando (FX-07-02):** `inventario`. Se define para el Flan una receta con 20 g de queso; repetir un ingrediente se rechaza; se quita la receta de la Gaseosa. Verificación: ambas recetas.

### Etapa 3: proveedores

- [ ] Listado, alta, edición y estado.

**Hecho cuando (FX-07-03):** `inventario`. Se crea un proveedor solo con nombre, se edita, se desactiva y no se puede pedir una orden a su nombre.

### Etapa 4: órdenes y recepción

- [ ] Listado, editor, pedir, recibir y cancelar.
- [ ] Prueba de la vista previa de totales.
- [ ] Verificación `FX-07-04`.

**Hecho cuando (FX-07-04):** `inventario`. Se recibe `OC-0002`, que ya no ofrece recibirse; se agrega a `OC-0003` la línea Pan 10 × 230 y se pide. Verificación: Carne 7000 con costo 8,5; `OC-0003` `ORDERED` con total 7800.

## Criterios de aceptación

- CASHIER no accede a `/inventory` ni `/purchasing`.
