# SPEC-04: Catálogo y mesas

**Depende de:** 02 · **Hito:** H2 · **Tablas:** `categories`, `menu_items`, `dining_tables`

## Objetivo

Administrar el menú y las mesas que usan las ventas.

## Alcance

Incluye categorías, productos y mesas. Las recetas van en la spec 05. No incluye imágenes, combos, variantes ni plano del salón.

## Reglas de negocio

| ID | Regla |
|---|---|
| RN-04-01 | El nombre de categoría es único sin distinguir mayúsculas y se guarda sin espacios sobrantes |
| RN-04-02 | Todo producto pertenece a una categoría |
| RN-04-03 | El precio es mayor o igual que 0 |
| RN-04-04 | El SKU es opcional y único |
| RN-04-05 | Un producto no disponible no puede agregarse a ventas |
| RN-04-06 | Una categoría inactiva no admite productos nuevos y sus productos no se ofrecen |
| RN-04-07 | Cambiar un precio o un nombre no afecta ventas ya cargadas |
| RN-04-08 | El número de mesa es positivo y único; la capacidad, mayor que 0 |
| RN-04-09 | Categorías, productos y mesas no se eliminan: se desactivan |

La ocupación de una mesa no se guarda: se deduce de la existencia de una venta abierta (se expone en la spec 08).

La categoría se crea activa. `PUT` reemplaza sus datos y estado (`name`, `description`, `isActive`) con la versión leída: si cambió responde 409 `categories.modified`; un nombre repetido, 409 `categories.name_taken`. El listado incluye las inactivas para cualquier usuario autenticado, se pagina y se ordena por nombre. No hay consulta por identificador.

## Diseño

| Capa | Elementos |
|---|---|
| Domain | `Category`, `MenuItem`, `DiningTable`, `Money` |
| Application | Alta, edición, consulta y estado de cada entidad |
| Puertos | `ICategoryRepository`, `IMenuItemRepository`, `IDiningTableRepository` |
| Infrastructure | Mapeos y repositorios |

**Auditoría:** altas, cambios y bajas lógicas; el cambio de precio como `catalog.price_changed` con valor anterior y nuevo. Categorías: `categories.created`, `categories.updated` (incluye la reactivación) y `categories.deactivated`.

## Persistencia

- `ux_categories_name_ci` sobre `LOWER(name)`, con SQL en la migración.
- `ux_menu_items_sku` como índice único parcial.
- Restricciones de precio, número y capacidad según la referencia.

## API

| Método y ruta | Acceso |
|---|---|
| `GET /api/v1/categories` | Autenticado |
| `POST /api/v1/categories`, `PUT /api/v1/categories/{id}` | ADMIN |
| `GET /api/v1/menu-items` (filtros por categoría, texto y disponibilidad) | Autenticado |
| `GET /api/v1/menu-items/{id}` | Autenticado |
| `POST /api/v1/menu-items`, `PUT /api/v1/menu-items/{id}` | ADMIN |
| `PUT /api/v1/menu-items/{id}/availability` | ADMIN |
| `GET /api/v1/tables` | Autenticado |
| `POST /api/v1/tables`, `PUT /api/v1/tables/{id}` | ADMIN |

## Etapas

### Etapa 1: categorías

- [x] Dominio, migración, casos de uso y endpoints.

**Hecho cuando:** `"Bebidas"` y `"bebidas "` se consideran duplicadas.

### Etapa 2: productos

- [ ] Dominio, migración, casos de uso, filtros y paginación.

**Hecho cuando:** se administra el menú y el cambio de precio queda auditado.

### Etapa 3: mesas

- [ ] Dominio, migración, casos de uso y endpoints.

**Hecho cuando:** un número de mesa repetido devuelve 409.

## Criterios de aceptación

- CASHIER consulta y recibe 403 al intentar modificar.
