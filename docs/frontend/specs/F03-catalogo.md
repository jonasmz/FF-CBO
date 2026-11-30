# SPEC-F03: Catálogo, mesas, descuentos y medios de pago

**Depende de:** F02 · **Hito:** W2 · **Backend:** specs [04](../../specs/04-catalogo-mesas.md), [07](../../specs/07-caja.md) y [08](../../specs/08-ventas.md)
**Endpoints:** `/categories`, `/menu-items*`, `/tables`, `/discounts`, `/payment-methods`

## Objetivo

Administrar los datos que usan las ventas. Solo ADMIN (SF-08).

## Reglas

| ID | Regla |
|---|---|
| RU-03-01 | Nada se elimina: se activa o desactiva |
| RU-03-02 | Productos distingue "disponible" (editable aparte) de "ofrecido" (disponible y categoría activa), con el motivo |
| RU-03-03 | Al editar un producto se ofrecen categorías activas y la que ya tiene |
| RU-03-04 | Los productos se filtran por categoría, texto y ofrecidos, usando los parámetros de la API; los filtros quedan en la URL |
| RU-03-05 | Un descuento muestra si está vigente hoy en la zona del restaurante |
| RU-03-06 | El valor de un descuento se presenta como porcentaje o importe según su tipo |

## Diseño

| Área | Elementos |
|---|---|
| `features/catalog` | Pantallas de categorías, productos, mesas, descuentos y medios de pago, con un patrón común de listado y formulario en diálogo |

Categorías, mesas, descuentos y medios de pago no tienen consulta por identificador: la edición parte de la fila del listado y, ante un 409, se recarga el listado.

## Etapas

### Etapa 1: categorías y mesas

- [x] Listados, altas, ediciones y estado.

**Hecho cuando (FX-03-01):** `maestros`. Crear `bebidas ` y una segunda mesa 1 muestra su error; se desactiva la mesa 4.

### Etapa 2: productos

- [x] Listado con filtros, formulario y disponibilidad.
- [x] Verificación `FX-03-02`.

**Hecho cuando (FX-03-02):** `maestros`. Filtrar por `Comidas` y buscar `HAM` devuelve lo esperado; Papas fritas y Pan dulce figuran no ofrecidos, cada uno con su motivo; se cambia el precio del Flan a 2800 y Papas fritas pasa a disponible. Verificación: ambos cambios.

### Etapa 3: descuentos y medios de pago

- [ ] Pantallas de ambos.

**Hecho cuando (FX-03-03):** `ventas`. `Vencido 20 %` figura no vigente; se crea `Promo 15 %`; cambiar si `CASH` afecta el efectivo muestra que está bloqueado; se desactiva y reactiva `BANK_TRANSFER`.

## Criterios de aceptación

- CASHIER no accede a `/catalog`.
- Un error de unicidad nunca pierde lo escrito en el formulario.
