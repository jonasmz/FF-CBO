# SPEC-11: Reportes operativos y exportación

**Depende de:** 08, 09 (la spec 10 no es requisito) · **Hito:** H7
**Tablas:** solo lectura (`sales`, `sale_payments`, `sale_adjustments`, `sale_refunds`, `cash_register_sessions`, `cash_register_entries`, `purchase_orders`, `ingredients`). Sin migraciones.

## Objetivo

Pasar de un reporte de ventas a un informe integral de la operación: ventas con su tendencia, cobros y deudas, vínculo entre cada venta y sus cobros, caja y compras; exportable a Excel con tablas y gráficos y a PDF.

## Alcance

Incluye consultas de reporte, exportación a Excel (`.xlsx`) y PDF, y auditoría de las exportaciones.
No incluye clientes ni cuentas corrientes (no existen en el modelo), envío automático por correo, reportes programados ni acceso de CASHIER (sigue siendo solo ADMIN).

Hoy existe `GET /reports/sales` (totales, productos, ventas por día) y `GET /reports/sales/export` (Excel sin estilos, escrito a mano en `XlsxWriter`). Esta spec los amplía; el contrato actual se conserva y solo se le agregan campos.

## Reglas de negocio

### Generales

- **RN-11-01:** el período son días del restaurante, ambos extremos incluidos, máximo 366 (como hoy). Solo ADMIN.
- **RN-11-02:** todo importe sale del dato guardado, nunca de recalcular el pasado. Las consultas son de solo lectura y no bloquean filas.
- **RN-11-03:** un reporte no mezcla definiciones: ventas se fechan por `completed_at`; cobros, por `paid_at`; devoluciones y ajustes, por `confirmed_at`. Cada tarjeta indica su criterio.

### Tendencia

- **RN-11-04:** con `compare=true` se calcula también el **período anterior**: el de igual longitud inmediatamente previo. Cada indicador devuelve `current`, `previous`, `delta` y `deltaPercent`.
- **RN-11-05:** `deltaPercent` es `null` si el valor previo es 0 (no se inventa un infinito). Redondeo a 1 decimal.
- **RN-11-06:** la dirección buena o mala depende del indicador (más anulaciones es malo, más ventas es bueno); la interfaz la decide con un campo `higherIsBetter` del indicador.

### Ventas

- **RN-11-07:** además de lo actual, se desglosa la venta neta por: tipo de venta (mesa o directa), categoría, empleado (sin empleado se agrupa aparte), medio de pago principal, hora del día y día de la semana. Todos en la zona del restaurante.
- **RN-11-08:** el desglose por categoría y producto descuenta anulaciones de producto, igual que el top actual.

### Cobros y deudas

- **RN-11-09:** **cobrado en el período** es la suma de `sale_payments` con `paid_at` en el período, sea cual sea el estado o la fecha de la venta, menos las devoluciones de dinero confirmadas en él. Se agrupa por medio de pago y por día.
- **RN-11-10:** **deuda abierta** es una foto de hoy: ventas `COMPLETED` cuyo saldo es positivo, con el saldo de `Sale.BalanceAmount` (total menos ajustes confirmados menos cobros). No depende del período. Se calcula con **una sola definición en SQL**, compartida con el filtro de ventas con deuda; no se duplica la fórmula.
- **RN-11-11:** la deuda se distribuye por antigüedad desde `completed_at`: 0 a 7, 8 a 30, 31 a 60 y más de 60 días, y por empleado de la venta (sin empleado, aparte). Se informan también la **deuda generada en el período** (ventas completadas en él con saldo hoy) y el **cobro de deuda** (cobros del período sobre ventas completadas antes).
- **RN-11-12:** **tasa de cobro** = cobrado de las ventas completadas en el período ÷ su venta neta. Con venta neta 0 es `null`.

### Ventas y cobros

- **RN-11-13:** el informe lista cada venta con su detalle de cobros. Entran las ventas completadas en el período y las que recibieron un cobro en él (una venta cobrada hoy y completada ayer aparece en ambos días).
- **RN-11-14:** cada venta muestra: id, número y fecha, tipo y mesa, empleado, estado, total, ajustes, cobrado, reintegrado y saldo. Cada cobro: id, fecha, medio, importe, referencia, usuario y sesión de caja. Una venta sin cobros aparece con la lista vacía; una con saldo se marca.
- **RN-11-15:** filtros combinables: estado, solo con deuda, medio de pago y empleado. Paginado (`pageSize` máximo 100).

### Caja y compras

- **RN-11-16:** caja: sesiones **cerradas** en el período con apertura, esperado, contado y diferencia, más totales de faltantes y sobrantes, y movimientos manuales de entrada y salida por usuario.
- **RN-11-17:** compras: órdenes **recibidas** en el período por proveedor (cantidad e importe) y ranking de ingredientes por gasto.
- **RN-11-18:** margen teórico por producto: precio menos el costo de su receta con el costo actual de cada ingrediente (S-03). Un producto sin receta o con un ingrediente sin costo no tiene margen. Es informativo: no recalcula el pasado.

### Exportación

- **RN-11-19:** Excel y PDF usan los mismos datos que la consulta en pantalla; no hay una segunda lógica de cálculo.
- **RN-11-20:** el informe de ventas y cobros exporta una fila por cobro y repite los datos de la venta; la venta sin cobros ocupa una fila con las columnas de cobro vacías. Tope de 20 000 ventas: si se supera, 422 `reports.too_large` y se pide acotar el rango.
- **RN-11-21:** cada exportación se audita (`reports.exported`) con tipo, formato, rango y filtros, sin los datos.
- **RN-11-22:** los archivos nombran el período y no incluyen datos de acceso. Fechas y horas en la zona del restaurante; importes con el formato numérico del archivo, no como texto.
- **RN-11-23:** el informe de ventas devuelve dos promedios diarios de la venta neta: `averageDailyAmount`, entre todos los días del período (con o sin ventas), y `averageActiveDayAmount`, solo entre los `activeDays` con al menos una venta completada (0 si no hubo ninguno). Ambos tienen tendencia con `compare=true` y salen en el resumen de Excel y PDF.

## Diseño

| Capa | Elementos |
|---|---|
| Domain | `Variation` (cálculo de delta y porcentaje), `AgingBucket` (tramos de antigüedad) |
| Application | `GetSalesReport` ampliado; `GetCollectionsReport`, `GetSalesPaymentsReport`, `GetCashReport`, `GetPurchasesReport`; `ExportReport` (arma el modelo y lo entrega al generador) |
| Puertos | `ISalesReportQuery` ampliado, `ICollectionsQuery`, `ISalesPaymentsQuery`, `ICashReportQuery`, `IPurchasesReportQuery`, `IReportRenderer` (Excel y PDF) |
| Infrastructure | Consultas SQL de solo lectura; fragmento SQL compartido del saldo |
| Api | Endpoints de reporte; generadores `XlsxReportWriter` y `PdfReportWriter` |

**Auditoría:** `reports.exported`.

### Excel

Hojas: **Resumen** (indicadores con tendencia y dos gráficos), **Ventas** (por día con gráfico, por hora, por categoría, productos), **Cobros y deudas** (cobrado por medio con gráfico, antigüedad, deuda por empleado), **Ventas y cobros** (tabla con filtros y ids), **Caja**, **Compras**.
Tablas de Excel con filtros, encabezados fijos, fila de totales, formatos numéricos y de fecha, anchos ajustados, formato condicional (deuda y diferencias de caja en rojo), gráficos nativos editables y hojas listas para imprimir (apaisado, ajustado al ancho).

### PDF

A4. Encabezado con el nombre del restaurante, período y quién lo generó; indicadores con tendencia; gráficos; tablas; pie con número de página. El informe de ventas y cobros va apaisado, con encabezado de tabla repetido en cada página y la venta y sus cobros agrupados sin partirse entre páginas.

### Herramientas

- Excel: **DocumentFormat.OpenXml** (SDK de Microsoft, MIT) con una capa propia pequeña. Reemplaza al `XlsxWriter`, que no admite estilos, tablas ni gráficos.
- PDF: **QuestPDF** con gráficos en SVG generados por el propio código (barras y líneas simples), sin biblioteca de gráficos.
- Ambas se validan en la etapa 1 antes de construir sobre ellas (S-14).

## API

| Método y ruta | Acceso |
|---|---|
| `GET /api/v1/reports/sales` (nuevo `compare`, nuevos desgloses) | ADMIN |
| `GET /api/v1/reports/collections` | ADMIN |
| `GET /api/v1/reports/sales-payments` (filtros `status`, `withDebt`, `paymentMethodId`, `employeeId`; paginado) | ADMIN |
| `GET /api/v1/reports/cash` | ADMIN |
| `GET /api/v1/reports/purchases` | ADMIN |
| `GET /api/v1/reports/overview/export?format=xlsx\|pdf` | ADMIN |
| `GET /api/v1/reports/sales-payments/export?format=xlsx\|pdf` (mismos filtros) | ADMIN |
| `GET /api/v1/reports/sales-summary/export?format=xlsx\|pdf` | ADMIN |
| `GET /api/v1/reports/debts/export?format=xlsx\|pdf` (foto de hoy) | ADMIN |

`from` y `to` en todos salvo deudas. `format` inválido devuelve 400 (`reports.invalid_format`). `GET /reports/sales/export` se reemplaza por `overview/export`.

## Etapas

### Etapa 1: herramientas y generadores base

- [x] Validar S-14: un libro con tabla, estilos y dos gráficos nativos, y un PDF con gráficos SVG, generados en la imagen `mcr.microsoft.com/dotnet/aspnet:10.0` sin paquetes adicionales (QuestPDF trae su fuente; no hace falta instalar fuentes ni bibliotecas nativas).
- [x] El Excel pasa el validador Open XML del SDK sin errores y el PDF se revisó a mano (A4, gráficos, encabezado repetido, número de página).
- [ ] Abrir el Excel en LibreOffice sin aviso de reparación: pendiente, no hay LibreOffice en el entorno de desarrollo. Abrir el libro de muestra del informe integral (etapa 6) en LibreOffice y en Excel.
- [x] Capa mínima de escritura de Excel (`ExcelBook`: hoja, tabla con filtros y totales, estilos, formato condicional, gráfico) y de PDF (`PdfDoc`: encabezado, pie, tabla, SVG). Se retira `XlsxWriter`; el export actual de ventas ya usa la capa nueva.

**Decisión de licencia:** QuestPDF con licencia Community (gratuita por debajo de 1 M USD anuales de ingresos de la empresa); si el negocio la supera, hay que comprar licencia o cambiar de biblioteca. Queda fijada en `PdfDoc`.

**Hecho cuando:** ambos archivos de muestra se generan en el contenedor y se abren sin avisos; queda decidida la licencia de QuestPDF.

### Etapa 2: ventas ampliadas y tendencias

- [x] `Variation` y `compare`; desgloses por tipo, categoría, empleado, medio de pago, hora y día de la semana. La categoría suma líneas netas de anulaciones de producto (RN-11-08), antes de descuentos y cortesías: no cuadra con la venta neta; los otros cinco sí. Hora y día salen completos, con ceros.
- [x] Prueba de dominio de `Variation` (cero previo, negativos, redondeo).

**Hecho cuando:** `compare=true` devuelve actual, previo y variación; los desgloses suman la venta neta del período.

### Etapa 3: cobros y deudas

- [x] Fragmento SQL compartido del saldo (`SaleBalanceSql`); el filtro de ventas con deuda lo usa.
- [x] Cobrado por medio y por día, deuda por antigüedad y por empleado, tasa de cobro (`GET /reports/collections`). La tasa usa los cobros menos devoluciones de las ventas del período entre su total menos anulaciones de producto y cortesías confirmadas.
- [x] Prueba de dominio de los tramos de antigüedad.

**Hecho cuando:** un escenario con cobro parcial, cobro posterior en otro día, ajuste y reintegro cuadra con `Sale.BalanceAmount` y el filtro de ventas con deuda.

### Etapa 4: ventas y cobros

- [x] Consulta paginada con filtros y cobros anidados (`GET /reports/sales-payments`; el número de venta es su id; orden por fecha descendente).

**Hecho cuando:** cada venta del escenario muestra sus ids de cobro, las ventas sin cobro salen con lista vacía y la suma de cobros coincide con el reporte de cobros.

### Etapa 5: caja, compras y margen

- [x] Caja del período (`GET /reports/cash`), compras por proveedor, ranking de gasto y margen teórico (`GET /reports/purchases`). Faltante y sobrante salen de la diferencia de cada sesión cerrada; las entradas y salidas manuales son las de esas sesiones. El margen usa `unit_price` actual y trata un costo 0 como ingrediente sin costo.

**Hecho cuando:** diferencias, entradas y salidas manuales coinciden con el resumen de cada sesión (`cash-sessions/{id}/summary`) y las compras con las órdenes recibidas.

### Etapa 6: Excel integral

- [x] Libro del informe integral, del informe de ventas y cobros y del de deudas, según el diseño (`ReportWorkbooks`). El integral incluye la hoja Ventas y cobros del período completo y por eso también cae en el tope.
- [x] Endpoints `overview/export`, `sales-payments/export` y `debts/export`, tope de 20 000 ventas (`reports.too_large`) y auditoría `reports.exported`. `GET /reports/sales/export` sigue vivo hasta que el frontend (F13) migre; luego se retira.
- [ ] Abrir el libro integral en LibreOffice y en Excel (pendiente, ver etapa 1): hoy solo pasa el validador Open XML.

**Hecho cuando:** los tres libros se abren sin avisos, los gráficos y las tablas responden a filtros y los totales coinciden con la pantalla.

### Etapa 7: PDF

- [x] Los mismos tres informes en PDF (`ReportPdfs`), con gráficos SVG y encabezados repetidos. El encabezado indica el restaurante (`Restaurant:Name`, por defecto «Buena Onda») y el correo de quien lo genera. En ventas y cobros el encabezado de columnas va en el de página y cada venta con sus cobros es un bloque indivisible.
- [x] Prueba de integración del recorrido: escenario completo, consultas y descarga de ambos formatos (el archivo es un `.xlsx` válido o un PDF) y auditoría de las seis descargas.
- [ ] Revisar a mano un PDF de muestra en el contenedor (pendiente: no se abrió visualmente en esta etapa).

**Hecho cuando:** los PDF no parten una venta entre páginas, muestran número de página y se generan en la imagen de contenedor.

### Resumen de ventas del período

Descarga desde `/reports/sales`, en Excel y PDF, para el rango elegido:

- **Totales:** venta total, venta neta, ventas completadas, promedio por venta y cobrado neto.
- **Cobros:** total cobrado, devuelto y neto, con el desglose por medio de cobro.
- **Anulaciones, cortesías, reintegros y deuda:** cantidad e importe de cada una; deuda abierta hoy y generada en el período.
- **Detalle de ventas:** cada venta completada en el período (por fecha de completado) con sus productos (cantidad, precio unitario e importe, netos de anulaciones de producto) y sus cobros con el medio.
- **Productos vendidos:** cantidad y total vendido por producto (suma de todas sus ventas del período).

En el PDF, la primera página lleva los totales, los cobros y las anulaciones y deuda; el detalle y los productos empiezan en la segunda. El Excel tiene las hojas Resumen, Ventas (una fila por producto de cada venta), Cobros y Productos. Mismo tope de 20 000 ventas y misma auditoría (`reports.exported`, tipo `sales-summary`).

## Criterios de aceptación

- Ningún importe de un reporte difiere de la pantalla de venta, el resumen de caja o el listado de deudas del mismo momento.
- CASHIER recibe 403 en todos los endpoints de reportes.
- Un rango sin movimientos devuelve ceros y listas vacías, no errores, y los archivos se generan igual.
- Cada exportación deja un evento de auditoría.
