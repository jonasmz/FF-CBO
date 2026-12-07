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
| `/reports/sales` | Ventas: por hora, día de la semana, tipo, categoría, empleado y productos; descarga del resumen de ventas en Excel y PDF (ver [spec 11](../../specs/11-reportes.md)) |
| `/reports/collections` | Cobros y deudas: cobrado por medio y día, antigüedad, deuda por empleado, tasa de cobro |
| `/reports/sales-payments` | Ventas y cobros: tabla paginada con filtros; cada venta se abre con sus cobros |
| `/reports/operations` | Caja (sesiones y diferencias) y compras (proveedores, gasto y margen) |

Las secciones comparten una barra de filtros: rango de fechas con atajos (hoy, ayer, últimos 7 días, mes actual, mes anterior) y, opcionalmente, hora de inicio y de fin (etapa 8), interruptor **Comparar con el período anterior** y botones de descarga. El rango y el filtro viajan en la URL, como en el listado de ventas.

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

El orden pone antes lo que permite revisar la operación real (ventas con sus cobros y las descargas) y deja al final los gráficos, que son lo único que añade una dependencia. Cada etapa deja la aplicación usable.

### Etapa 1: estructura, filtros e indicadores

- [x] Rutas por sección (`/reports` resumen; las demás se añaden en su etapa), barra de filtros con atajos y comparación, y estado en la URL. El menú apunta a `/reports`; `/reports/sales` (pantalla anterior) sigue vivo hasta que la etapa 4 lo reemplace por la sección Ventas.
- [x] `kpi-card` y `trend-badge`; resumen con los indicadores de ventas y su tendencia, y el estado vacío con ceros y guiones.
- [x] Conjunto de datos `reportes` en la herramienta de fixtures: ventas con cobro parcial y posterior, deuda, anulación, reintegro y una sesión de caja con diferencia. La deuda antigua no se puede crear por la API (no retrasa fechas): toda la deuda queda en el tramo de 0 a 7 días.

**Hecho cuando (FX-13-01):** `reportes`. El resumen muestra los indicadores; con la comparación activa aparecen las tendencias y un rango sin ventas muestra ceros y guiones.

### Etapa 2: ventas y cobros

- [x] Tabla paginada en el servidor con filtros (estado, con deuda, medio, empleado) y cobros desplegables; enlace a la venta y copia del id de cobro.
- [x] Descarga Excel y PDF de este informe con los filtros activos, con progreso y errores (`reports.too_large` pide acotar el rango).

**Hecho cuando (FX-13-02):** continúa FX-13-01. Cada venta del escenario muestra los ids de sus cobros; las que no tienen cobros se ven con lista vacía; el filtro de deuda deja solo las que deben; los dos archivos se descargan y sus filas coinciden con la tabla.

### Etapa 3: cobros y deudas

- [x] Cobrado por medio y por día, tasa de cobro, deuda abierta por antigüedad y por empleado.
- [x] Aviso y enlace al listado de ventas con deuda; descarga Excel y PDF de deudas.

**Hecho cuando (FX-13-03):** continúa FX-13-01. La deuda del escenario aparece en su tramo de antigüedad, coincide con el filtro de ventas con deuda y el enlace lleva a ese listado.

### Etapa 4: ventas ampliadas y descarga integral

- [x] Sección Ventas: por hora, día de la semana, tipo, categoría, empleado, medio de pago y productos, en tablas.
- [x] Descarga Excel y PDF del informe integral. Se retira la llamada a `/reports/sales/export` (y se puede quitar el endpoint en la API).

**Hecho cuando (FX-13-04):** continúa FX-13-01. Los seis archivos de las etapas 2 a 4 se descargan con el nombre del período, se abren sin avisos y sus totales coinciden con la pantalla.

### Etapa 5: caja y compras

- [x] Sesiones con esperado, contado y diferencia resaltada.
- [x] Compras por proveedor, gasto por ingrediente y margen por producto.

**Hecho cuando (FX-13-05):** continúa FX-13-01. La diferencia de caja del escenario aparece resaltada y los totales coinciden con el resumen de la sesión.

### Etapa 6: gráficos

- [x] Instalar `chart.js` y crear el envoltorio `chart` con el tema.
- [x] Ventas por día, por hora y por día de la semana; por tipo y por categoría; cobrado por medio.

**Hecho cuando (FX-13-06):** continúa FX-13-01. Los gráficos se ven bien en tema claro y oscuro, cada uno tiene su resumen accesible y el paquete inicial no crece.

### Etapa 7: paneles movibles y redimensionables

Hoy los paneles de `/reports` están en una grilla fija. Esta etapa permite organizarlos como en Grafana.

- [ ] Cada widget, gráfico y tabla del resumen es un panel con posición y tamaño propios sobre una grilla de 12 columnas. Se usa una librería de grilla arrastrable (`angular-gridster2` o equivalente), que se instala solo en las rutas de reportes.
- [ ] Botón **Editar disposición**: solo en ese modo los paneles se arrastran y se redimensionan; fuera de él la vista es de solo lectura, para no mover nada por accidente en tablet.
- [ ] La disposición se guarda por usuario en `localStorage` (clave con el id de usuario) y se restaura al volver. **Restaurar disposición original** vuelve a la predeterminada. Un panel que ya no existe o uno nuevo se resuelve con la predeterminada, sin romper la guardada.
- [ ] Teclado: en modo edición, un panel enfocado se mueve con las flechas y se redimensiona con Mayús + flechas; los cambios se anuncian en una región `aria-live`.
- [ ] Táctil: el arrastre funciona con el dedo desde un asa de 44 px y no bloquea el desplazamiento de la página fuera del asa.
- [ ] Tamaños mínimos por tipo de panel (un widget no baja de 2 columnas por 2 filas; un gráfico, de 4 por 4) y los gráficos se redibujan al cambiar de tamaño.
- [ ] En pantallas estrechas (menos de 768 px) la grilla pasa a una columna en el orden guardado y no se edita.

No incluye guardar la disposición en el servidor ni compartirla entre usuarios; si se pide, sería una spec aparte con endpoint.

**Hecho cuando (FX-13-07):** continúa FX-13-01. Con **Editar disposición** se mueve y redimensiona un panel con ratón, con dedo y con teclado; al recargar la disposición se conserva; **Restaurar** vuelve a la original; fuera del modo edición no se puede arrastrar nada.

### Etapa 8: rango con hora

Depende de la etapa 8 de la [SPEC-11](../../specs/11-reportes.md).

- [ ] En la barra de filtros, el interruptor **Indicar hora** muestra dos campos `HH:mm` junto a las fechas: **Desde** (vacío = 00:00) y **Hasta** (vacío = fin del día). Apagado, se comporta como hoy.
- [ ] `fromTime` y `toTime` viajan en la URL y en los parámetros de consulta y de descarga; los atajos siguen sin hora.
- [ ] Un rango con hora rotula las tarjetas y los gráficos con fecha y hora; el desglose por día marca como parciales los extremos y los promedios diarios muestran un guion con una nota ("no aplica con horas").
- [ ] Un rango con inicio no anterior al fin muestra el error en el campo, sin llamar a la API; `reports.invalid_date_range` usa el avisador común.

**Hecho cuando (FX-13-08):** continúa FX-13-01. Con 01/12 17:00 a 02/12 02:00 las tarjetas muestran solo ese tramo, el rango y las horas sobreviven a recargar la página y los tres archivos se descargan con el rango rotulado.

## Criterios de aceptación

- Ningún importe de la pantalla difiere del de la venta, la caja o el listado de deudas.
- Todas las secciones se usan en tablet y en PC, con objetivos táctiles de 44 px como el resto de la interfaz.
- CASHIER no ve el menú ni accede por URL.
- El paquete inicial de la aplicación no crece por los gráficos ni por la grilla (carga diferida de las rutas de reportes).
