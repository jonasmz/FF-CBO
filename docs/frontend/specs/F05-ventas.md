# SPEC-F05: Salón y ventas

**Depende de:** F03, F04 · **Hito:** W3 · **Backend:** [spec 08](../../specs/08-ventas.md)
**Endpoints:** `/tables/occupancy`, `/sales*`, `/menu-items`, `/categories`, `/discounts`, `/payment-methods`, `/employees`

## Objetivo

Atender mesas y ventas directas con pocos toques: cargar productos, aplicar descuentos, cobrar, completar o cancelar.

## Alcance

Incluye el salón, la pantalla de venta y el listado. Anulaciones, cortesías y reintegros van en F06.
No incluye división de cuentas ni cambio de mesa. La impresión de tickets y comandas se implementará más adelante, en una spec propia (SF-04).

## Pantallas

| Ruta | Contenido |
|---|---|
| `/floor` | Mesas como tarjetas: número, nombre, capacidad, libre u ocupada, total y saldo; botón de venta directa |
| `/sales/{id}` | Productos por categoría y buscador; líneas, descuentos, cobros, total, cobrado y saldo; acciones |
| `/sales` | Listado con filtros por estado, mesa, empleado y fechas, paginado |

En PC la venta muestra productos y cuenta en dos columnas; en tablet vertical, en dos pestañas con el total siempre visible.

## Reglas

| ID | Regla |
|---|---|
| RU-05-01 | Tocar una mesa libre abre su venta; una ocupada, la continúa. Si otra persona la ocupó antes, se avisa y se abre la existente |
| RU-05-02 | Una mesa inactiva solo aparece si conserva una venta abierta |
| RU-05-03 | El salón se actualiza cada 15 segundos, al volver a la pestaña y tras cada operación (SF-05) |
| RU-05-04 | Solo se pueden elegir productos ofrecidos; no se envían precios |
| RU-05-05 | Tocar un producto suma una unidad a su línea; si no la hay, agrega una de cantidad 1. También se agrega una nueva si la línea tiene observaciones, otro precio, o una anulación o cortesía pendiente o confirmada. La cantidad admite tres decimales |
| RU-05-06 | Las operaciones sobre una venta se envían de a una; cada respuesta reemplaza la venta en pantalla |
| RU-05-07 | El cobro propone el saldo, admite varios medios activos y una referencia |
| RU-05-08 | En un medio que afecta el efectivo, "Paga con" calcula el vuelto; solo se envía lo aplicado (SF-06) |
| RU-05-09 | Si la respuesta de un alta de línea o de un cobro se pierde, se recarga la venta antes de permitir repetir (RU-G-05) |
| RU-05-10 | Cobrar y completar requieren caja abierta: sin ella se avisa y se ofrece abrirla |
| RU-05-11 | Completar con saldo pendiente se permite y la confirmación lo muestra |
| RU-05-12 | Cancelar pide motivo y no se ofrece si hay cobros |
| RU-05-13 | Una venta completada o cancelada se muestra sin edición; la completada con saldo admite cobros |
| RU-05-14 | Un empleado que la lista no devuelve (inactivo para CASHIER) se muestra como "Empleado #id" |
| RU-05-15 | El empleado y las observaciones de la venta, y la cantidad y observaciones de una línea, se editan con la versión leída (RU-G-06) |
| RU-05-16 | El listado marca "Con deuda" las ventas completadas con saldo mayor que cero y ofrece "Con deuda" entre los estados para listar solo esas (`withDebt`) |

## Diseño

| Área | Elementos |
|---|---|
| `features/sales` | `SalesApi`, `SaleStore` (venta actual y cola de operaciones), salón, venta, selector de productos, diálogos de línea, descuento, cobro y cancelación, listado |
| `shared` | Entrada de importe y de cantidad, aptas para tacto; cálculo de vuelto y saldo en centavos |

El empleado opcional se elige en el salón ("Atiende") y se envía al abrir la venta. El total y el saldo de una mesa salen de las ventas abiertas (`GET /sales?status=OPEN`).

Mientras hay operaciones en curso no se editan líneas ni datos de la venta, para enviar la versión vigente. Si se pierde una respuesta, las que esperaban en la cola no se envían y se avisa (RU-05-09).

Se ofrecen los descuentos activos que la venta no tiene, incluidos los fuera de vigencia, que muestran sus fechas: la API decide si se aplican (RU-G-01). Un rechazo del cobro por superar el saldo relee la venta. "Completar" no se ofrece en una venta sin líneas.

En el listado, "Desde" y "Hasta" son días inclusive en la zona del restaurante; se envían como instantes, con `to` en el comienzo del día siguiente a "Hasta". Por debajo de 1024 px, quien atiende se muestra bajo el nombre de la venta.

El catálogo se carga completo al entrar a una venta y se vuelve a leer ante `sales.product_not_offered`.

## Etapas

### Etapa 1: salón y apertura

- [x] Salón, apertura de venta de mesa y directa, empleado opcional.

**Hecho cuando (FX-05-01):** `jornada`. Se ven las mesas 1 a 4 y no la 9; abrir la mesa 1 la marca ocupada; una segunda pestaña que intenta abrirla termina en la misma venta; se abre una venta directa.

### Etapa 2: líneas

- [x] Selector de productos, alta, edición y baja de líneas, datos de la venta.
- [x] Verificación `FX-05-02`.

**Hecho cuando (FX-05-02):** `jornada`. En la mesa 1 se cargan 2 Hamburguesa y 2 Gaseosa, probando editar cantidad y quitar y volver a agregar una línea; Papas fritas y Pan dulce no se pueden elegir. Verificación: total 13000.

### Etapa 3: descuentos y cobros

- [x] Aplicar y quitar descuentos; cobrar con vuelto.
- [x] Prueba del cálculo de vuelto y saldo.
- [x] Verificación `FX-05-03`.

**Hecho cuando (FX-05-03):** continúa FX-05-02. `Promo 10 %` deja 11700; `Vencido 20 %` se rechaza; se cobran 5000 en efectivo pagando con 6000 (vuelto 1000) y 6700 con débito; cobrar de más se rechaza. Verificación: saldo 0, dos cobros y efectivo esperado 15000.

### Etapa 4: completar y cancelar

- [x] Ambas acciones, con confirmación.
- [x] Verificación `FX-05-04`.

**Hecho cuando (FX-05-04):** continúa FX-05-03. Se completa la mesa 1 y queda libre; se abre la mesa 2, se carga un Flan y se cancela con motivo. Verificación: stock Pan 68, Carne 4700, Queso 940 y Gaseosa lata 22; una venta `COMPLETED` y una `CANCELLED`.

### Etapa 5: listado

- [x] Filtros en la URL, paginación y acceso al detalle.

**Hecho cuando (FX-05-05):** `ventas`. Por estado aparecen 1 abierta y 2 completadas; mesa 1 devuelve V1; el filtro de hoy, las tres; un rango de ayer, ninguna.

## Criterios de aceptación

- La jornada de mesa, descuento, cobro y cierre se completa en una tablet sin teclado físico.
- Ningún toque repetido duplica líneas o cobros mientras la solicitud está en curso.
