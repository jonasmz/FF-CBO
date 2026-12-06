# SPEC-F13: Reportes operativos

**Depende de:** F05, F06 y la etapa que corresponda de la [spec 11](../../specs/11-reportes.md) · **Hito:** W7 · **Backend:** [spec 11](../../specs/11-reportes.md)
**Endpoints:** `/reports/sales`, `/reports/collections`, `/reports/sales-payments`, `/reports/cash`, `/reports/purchases`, `/reports/*/export`

## Objetivo

Convertir la pantalla de reportes de ventas en un panel de gestión del buffet: indicadores con tendencia, gráficos, cobros y deudas, vínculo entre ventas y cobros, caja y compras, con descarga en Excel y PDF.

## Alcance

Incluye la reorganización de `/reports` en secciones, los componentes de indicador y gráfico, y las descargas.
No incluye reportes programados, envío por correo ni acceso de CASHIER (solo ADMIN, como hoy). El panel de inicio (F08) no cambia y sigue mostrando solo el estado actual (SF-10).

## Pantallas

| Ruta | Contenido |
|---|---|
| `/reports` | Resumen: indicadores con tendencia, ventas por día y cobrado por medio, deuda abierta |
| `/reports/sales` | Ventas: por hora, día de la semana, tipo, categoría, empleado y productos |
| `/reports/collections` | Cobros y deudas: cobrado por medio y día, antigüedad, deuda por empleado, tasa de cobro |
| `/reports/sales-payments` | Ventas y cobros: tabla paginada con filtros; cada venta se abre con sus cobros |
| `/reports/operations` | Caja (sesiones y diferencias) y compras (proveedores, gasto y margen) |

Las secciones comparten una barra de filtros: rango de fechas con atajos (hoy, ayer, últimos 7 días, mes actual, mes anterior), interruptor **Comparar con el período anterior** y botones de descarga. El rango y el filtro viajan en la URL, como en el listado de ventas.

## Reglas

- Solo ADMIN ve el menú y las rutas; la API ya responde 403 a CASHIER.
- **Tendencia:** una flecha y el porcentaje junto al valor; verde si mejora y rojo si empeora según `higherIsBetter` (más anulaciones es malo). Sin período previo o con previo en 0 se muestra un guion, nunca un porcentaje inventado. El color nunca es la única señal: lleva flecha y texto accesible ("subió 12,5 % respecto del período anterior").
- Cada indicador indica su criterio en un texto de ayuda (ventas por fecha de completado; cobros por fecha de cobro; deuda a hoy).
- Los gráficos usan los colores del tema (claro y oscuro) y tienen una tabla equivalente o un resumen accesible.
- Las tablas largas usan `paged-table`; la tabla de ventas y cobros pagina en el servidor.
- En ventas y cobros, el id de la venta enlaza a `/sales/{id}`; el id de cobro se muestra y se puede copiar.
- Con deuda abierta, se muestra un aviso con acceso directo al listado de ventas con deuda.
- Las descargas muestran progreso y los errores usan el avisador común. Un informe de ventas y cobros que supera el tope (`reports.too_large`) pide acotar el rango.
- Un rango sin movimientos muestra los estados vacíos de cada sección, no error.

## Diseño

| Pieza | Contenido |
|---|---|
| `shared/kpi-card` | Valor, etiqueta, ayuda y `trend-badge` |
| `shared/trend-badge` | Flecha, porcentaje y texto accesible |
| `shared/chart` | Envoltorio de `@openng/optimus-ui/chart`: barras, líneas, dona y barras horizontales, con colores del tema |
| `features/reports` | Una página por sección, `reports-api.ts` ampliado y `report-filters` compartido |

**Dependencia nueva:** `chart.js`, que el componente de gráficos de Optimus UI necesita y hoy no está en `package.json`. Se instala con `pnpm add chart.js` y se registra solo lo usado, para no engordar el paquete.

## Etapas

### Etapa 1: estructura, filtros e indicadores

- [ ] Rutas por sección, barra de filtros con atajos y comparación, y estado en la URL.
- [ ] `kpi-card` y `trend-badge`; resumen con los indicadores de ventas y su tendencia.
- [ ] Conjunto de datos `reportes` en la herramienta de fixtures: ventas con cobro parcial y posterior, deuda antigua, anulación, reintegro y una sesión de caja con diferencia.

**Hecho cuando (FX-13-01):** `reportes`. El resumen muestra los indicadores; con la comparación activa aparecen las tendencias y un rango sin ventas muestra ceros y guiones.

### Etapa 2: gráficos

- [ ] Instalar `chart.js` y crear el envoltorio `chart` con el tema.
- [ ] Ventas por día, por hora y por día de la semana; ventas por tipo y por categoría.

**Hecho cuando (FX-13-02):** continúa FX-13-01. Los gráficos se ven bien en tema claro y oscuro, y cada uno tiene su resumen accesible.

### Etapa 3: cobros y deudas

- [ ] Cobrado por medio y por día, tasa de cobro, deuda abierta por antigüedad y por empleado.
- [ ] Aviso y enlace al listado de ventas con deuda.

**Hecho cuando (FX-13-03):** continúa FX-13-01. La deuda del escenario aparece en su tramo de antigüedad, coincide con el filtro de ventas con deuda y el enlace lleva a ese listado.

### Etapa 4: ventas y cobros

- [ ] Tabla paginada con filtros (estado, con deuda, medio, empleado) y cobros desplegables.
- [ ] Enlace a la venta y copia del id de cobro.

**Hecho cuando (FX-13-04):** continúa FX-13-01. Cada venta del escenario muestra los ids de sus cobros; las que no tienen cobros se ven con lista vacía; el filtro de deuda deja solo las que deben.

### Etapa 5: caja y compras

- [ ] Sesiones con esperado, contado y diferencia resaltada.
- [ ] Compras por proveedor, gasto por ingrediente y margen por producto.

**Hecho cuando (FX-13-05):** continúa FX-13-01. La diferencia de caja del escenario aparece resaltada y los totales coinciden con el resumen de la sesión.

### Etapa 6: descargas

- [ ] Botones de Excel y PDF del informe integral, de ventas y cobros (con los filtros activos) y de deudas.
- [ ] Reemplazar la llamada a `/reports/sales/export` y mostrar progreso y errores.

**Hecho cuando (FX-13-06):** continúa FX-13-01. Los seis archivos se descargan con el nombre del período, se abren sin avisos y sus totales coinciden con la pantalla.

## Criterios de aceptación

- Ningún importe de la pantalla difiere del de la venta, la caja o el listado de deudas.
- Todas las secciones se usan en tablet y en PC, con objetivos táctiles de 44 px como el resto de la interfaz.
- CASHIER no ve el menú ni accede por URL.
- El paquete inicial de la aplicación no crece por los gráficos (carga diferida de las rutas de reportes).
