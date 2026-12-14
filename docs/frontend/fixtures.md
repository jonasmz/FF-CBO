# Fixtures del frontend

Un **fixture** (`FX-<spec>-<etapa>`) es la prueba de avance de una etapa: un conjunto de datos reproducible, cargado en la API real, más los pasos y el resultado esperado. Cada spec define sus fixtures; el [roadmap](roadmap.md) registra cuáles pasan.

## Herramienta

Se construye en [F00, etapa 4](specs/F00-fundamentos.md#etapa-4-fixtures). Scripts de Node sin dependencias, en `web/fixtures/`, que solo usan la API HTTP y Mailpit.

```
web/fixtures/
  .env.example      Variables, sin valores secretos
  reset-db.sh       Recrea la base de fixtures
  load.mjs          Carga un dataset
  verify.mjs        Comprueba el resultado de un fixture
  lib/              Configuración, protecciones, cliente de API y utilidades
  datasets/         Un archivo por dataset
  checks/           Un archivo por spec
```

| Comando | Efecto |
|---|---|
| `./fixtures/reset-db.sh` | Elimina y migra la base de fixtures (con la API detenida) |
| `pnpm fixtures:load <dataset>` | Carga el dataset y los anteriores |
| `pnpm fixtures:verify <FX-id>` | Consulta la API y compara con lo esperado; termina con error si difiere |

### Variables (`web/fixtures/.env`, no versionado)

| Variable | Uso |
|---|---|
| `FIXTURES_CONNECTION_STRING` | Base propia; su nombre debe contener `fixtures`. La cadena no admite comillas internas |
| `FIXTURES_API_URL` | `http://localhost:5215` |
| `FIXTURES_MAILPIT_URL` | `http://localhost:8025` |
| `FIXTURES_ADMIN_EMAIL`, `FIXTURES_ADMIN_PASSWORD` | Coinciden con `Seed:AdminEmail` y `Seed:AdminPassword` |
| `FIXTURES_USER_PASSWORD` | Contraseña de los usuarios creados por los fixtures |

La API se arranca contra la base de fixtures con la variable de entorno `ConnectionStrings__Default`, que tiene prioridad sobre `user-secrets`.

### Seguridad

- Los scripts se niegan a actuar si la API o Mailpit no son `localhost` o `127.0.0.1`, o si la base no contiene `fixtures` en su nombre.
- No hay contraseñas ni tokens versionados, y los scripts no los imprimen.

### Ciclo de verificación

1. Detener la API y ejecutar `reset-db.sh`.
2. Arrancar la API contra la base de fixtures.
3. `pnpm fixtures:load <dataset>`.
4. `pnpm start` y seguir los pasos del fixture.
5. `pnpm fixtures:verify <FX-id>`, si el fixture tiene verificación automática.

Cada fixture parte de una carga limpia, salvo que diga **Continúa FX-…**. La carga exige una base recién migrada: si ya hay datos, se aborta.

## Datasets

Son acumulativos: cada uno incluye los anteriores.

```
base → identidad → maestros → inventario → jornada → ventas → reversas → reportes
                       └─ volumen (opcional)
```

### `base`

Lo que crea la API al arrancar: roles, administrador, configuración y medios de pago `CASH`, `DEBIT_CARD`, `CREDIT_CARD`, `BANK_TRANSFER`.

### `identidad`

| Usuario | Rol | Estado |
|---|---|---|
| Administrador de `Seed:AdminEmail` | ADMIN | Activo |
| `cajero@fixtures.local` | CASHIER | Activo, con contraseña |
| `baja@fixtures.local` | CASHIER | Con contraseña, desactivado |

La contraseña se define como en producción: el script toma el enlace de Mailpit y llama a `reset-password`.

### `maestros`

| Entidad | Datos |
|---|---|
| Configuración | Nombre `Buena Onda`, moneda `ARS` |
| Empleados | `E01` Ana Pérez (vinculada a `cajero@`), `E02` Bruno Díaz, `E03` Carla Ruiz (inactiva) |
| Categorías | `Comidas`, `Bebidas`, `Postres`, `Temporada` (inactiva) |
| Mesas | 1 (4), 2 (4), 3 (2), 4 (6) y 9 (4, inactiva) |
| Descuentos | `Promo 10 %` (porcentaje 10), `Fijo 500` (importe 500), `Vencido 20 %` (porcentaje 20, terminó ayer) |

| SKU | Producto | Categoría | Precio | Estado |
|---|---|---|---|---|
| `HAM-01` | Hamburguesa | Comidas | 5000 | Disponible |
| `PAP-01` | Papas fritas | Comidas | 3000 | No disponible |
| `GAS-01` | Gaseosa | Bebidas | 1500 | Disponible |
| `POS-01` | Flan | Postres | 2500 | Disponible |
| `TEM-01` | Pan dulce | Temporada | 4000 | Disponible, no ofrecido |

### `volumen`

Se agrega sobre `maestros`: 25 empleados `V01` a `V25` (28 en total), para probar la paginación.

### `inventario`

| Ingrediente | Unidad | Costo inicial | Stock cargado | Stock final | Costo final |
|---|---|---|---|---|---|
| Pan | `un` | 200 | 50 | 70 | 220 |
| Carne | `g` | 8 | 5000 | 5000 | 8 |
| Queso | `g` | 10 | 1000 | 1000 | 10 |
| Gaseosa lata | `un` | 600 | 24 | 24 | 600 |

El stock cargado se ingresa con ajustes.

| Receta | Consumo por unidad |
|---|---|
| Hamburguesa | Pan 1, Carne 150, Queso 30 |
| Gaseosa | Gaseosa lata 1 |

Proveedor `Distribuidora Sur`, con tres órdenes:

| Orden | Estado | Líneas | Total |
|---|---|---|---|
| `OC-0001` | `RECEIVED` | Pan 20 × 220 | 4400 |
| `OC-0002` | `ORDERED` | Carne 2000 × 8,5 | 17000 |
| `OC-0003` | `DRAFT` | Queso 500 × 11 | 5500 |

### `jornada`

Caja abierta con 10000.

### `ventas`

Cargadas por `cajero@`.

| Venta | Tipo | Líneas | Descuento | Total | Cobros | Estado |
|---|---|---|---|---|---|---|
| V1 | Mesa 1 | 2 Hamburguesa, 2 Gaseosa | Promo 10 % (1300) | 11700 | `CASH` 5000, `DEBIT_CARD` 6700 | `COMPLETED` |
| V2 | Directa | 1 Hamburguesa, 1 Flan | — | 7500 | `CASH` 7500 | `COMPLETED` |
| V3 | Mesa 2 | 2 Gaseosa, 1 Flan | — | 5500 | — | `OPEN` |

Movimientos manuales: ingreso 2000 (`Cambio`) y egreso 500 (`Hielo`).

| Resultado | Valor |
|---|---|
| Efectivo esperado | 24000 |
| Stock | Pan 67, Carne 4550, Queso 910, Gaseosa lata 22 |

### `reversas`

Solicitudes de `cajero@`, ambas `PENDING`:

| Solicitud | Sobre | Detalle | Importe |
|---|---|---|---|
| Anulación | V3 | 1 Gaseosa, con reposición | 1500 |
| Reintegro | V2 | 1 Flan a 2500, sin reposición | 2500 |

### `reportes`

Sobre `reversas`. Un administrador confirma la anulación y el reintegro (en efectivo), y `cajero@` agrega ventas y cierra la caja.

| Venta | Líneas | Total | Cobros | Estado | Debe |
|---|---|---|---|---|---|
| V3 | 1 Gaseosa, 1 Flan (tras la anulación) | 4000 | `DEBIT_CARD` 4000 | `COMPLETED` | 0 |
| V4 | Mesa 3, 2 Hamburguesa | 10000 | `CASH` 4000 al completar y `DEBIT_CARD` 2000 después | `COMPLETED` | 4000 |
| V5 | Directa, 1 Gaseosa | 1500 | — | `COMPLETED` | 1500 |

| Resultado | Valor |
|---|---|
| Ventas del día | 5 (V1 a V5) |
| Deuda abierta | 5500, en 2 ventas, ambas en el tramo de 0 a 7 días |
| Caja | Cerrada: esperado 25500, contado 25000, diferencia −500 |

La API no permite retrasar fechas, así que no hay deuda de más de 7 días; ese tramo se prueba con datos reales o con pruebas del backend.

## Reglas para mantenerlos

- Cada etapa agrega su verificación en `checks/`, si la tiene.
- Cambiar un dato de un dataset obliga a revisar los valores esperados de todos los fixtures que lo usan.
- Las fechas son relativas al día de la carga.

## FX-12-01: gestión de combos

Dataset `maestros`, con dos productos cargados.

1. Como ADMIN, en **Catálogo → Combos**, crear un combo con 1 unidad de cada producto y 10 % de descuento. Antes de guardar, el formulario muestra precio de lista, descuento y precio final; el listado muestra los mismos importes.
2. Editarlo a importe fijo igual al precio de lista: se rechaza junto al campo **Importe**.
3. Desactivarlo y volver a activarlo.
4. Como CASHIER, el menú no muestra **Combos** y `/catalog/combos` no se abre.

## FX-12-02: combos en la venta

Dataset `ventas`, con un combo creado.

1. Abrir una mesa y tocar dos veces el combo: queda un bloque de cantidad 2 con el total esperado, y **Agregar descuento** está deshabilitado.
2. Tocar un producto del combo: aparece como línea suelta a precio de lista.
3. Restar y sumar uno desde el bloque, y quitar el combo entero.
4. En otra venta con un descuento aplicado, los combos están deshabilitados con su motivo.

## FX-12-03: ticket con combos

**Continúa FX-12-02.**

1. Completar una venta con un combo de cantidad 2 y un producto suelto, y abrir **Ticket**: el combo encabeza sus productos, sangrados, con su descuento; el producto suelto va después.
2. Subtotal menos **Descuentos de combos** es el total.
3. Imprimir: el papel coincide con la vista previa.

## FX-12-04: combos en la carta pública

Dataset `maestros`, con dos combos creados.

1. Sin iniciar sesión, abrir `/menu`: los combos están arriba, en un carrusel, con su precio final, el de lista tachado y lo que se ahorra.
2. En teléfono se desliza con el dedo; en PC, con las flechas si no entran todos.
3. Sumar un combo a **Mi pedido**: figura con su precio final.
4. Marcar no disponible un producto de un combo: el combo deja de verse.
5. Crear un combo eligiendo una imagen: la carta la muestra en lugar de las de sus productos. Al quitarla, vuelven las de los productos.
