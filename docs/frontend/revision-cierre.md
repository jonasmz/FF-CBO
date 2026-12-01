# Revisión de cierre del frontend (W6)

Realizada el 2026-11-30 sobre el entorno de desarrollo (`pnpm start` y la API contra una base nueva con el dataset [`maestros`](fixtures.md#maestros)), en un navegador de escritorio. El despliegue de `deploy/` se verificó aparte en [F09, etapa 2](specs/F09-cierre.md#etapa-2-despliegue).

## Recorrido de punta a punta (FX-09-03)

Hecho solo con la interfaz, alternando las sesiones de ADMIN y CASHIER.

| Paso | Rol | Resultado |
|---|---|---|
| Crear Pan (`un`, 200) y Carne (`g`, 8), y la receta de Hamburguesa (1 y 150) | ADMIN | Guardados |
| Crear un proveedor; pedir y recibir Pan 20 × 220 y Carne 3000 × 8,5 | ADMIN | Total 29900; stock 20 y 3000; costos 220 y 8,5 |
| Abrir caja con 10000 | CASHIER | Abierta |
| Mesa 1: 3 Hamburguesa y 1 Flan, con `Promo 10 %` | CASHIER | Total 15750 |
| Solicitar la anulación de 1 Hamburguesa, con reposición | CASHIER | Pendiente por 4500 |
| Confirmar la anulación | ADMIN | Saldo 11250 |
| Cobrar 11250 en efectivo, pagando con 12000, y completar | CASHIER | Vuelto 750; completada |
| Solicitar el reintegro de 1 Hamburguesa, con reposición | CASHIER | Pendiente por 4500 |
| Confirmar con devolución en efectivo | ADMIN | Confirmado |
| Cerrar caja contando 16750 | CASHIER | Esperado 16750, diferencia 0 |
| Revisar stock, arqueo y auditoría | ADMIN | Pan 19 y Carne 2850; resultado de ventas 6750; operaciones registradas |

## Permisos

El menú de CASHIER solo muestra inicio, salón, ventas, reversas, caja actual y su contraseña. Al abrir `/purchasing/orders` por la dirección ve "Sin permiso". Solicita las reversas sin opción de confirmarlas y cierra la caja sin ver antes el efectivo esperado (SF-09). Los permisos del resto de las pantallas se probaron en cada spec, y los de la API, en su [revisión de cierre](../revision-cierre.md#seguridad).

## Comprobaciones

| Punto | Resultado |
|---|---|
| `pnpm build` | Sin advertencias |
| `pnpm test` | 17 pruebas en verde |
| Registro de la API durante el recorrido | Sin errores ni respuestas 5xx |
| Consola del navegador | Revisada solo desde el cierre de caja en adelante: sin errores; se repite la advertencia `NG0318` ya [registrada](roadmap.md#defectos-pendientes) |

No se repitieron las pruebas del backend: la etapa no cambia la API.

## Límites conocidos

Ninguno impide desplegar; conviene decidir sobre ellos. Los de la API están en su [revisión de cierre](../revision-cierre.md#límites-conocidos).

| Límite | Efecto y posible mejora |
|---|---|
| Sin pruebas en dispositivos táctiles ni en Safari | Tablet y accesibilidad se revisaron en un navegador de escritorio (SF-07). Probar en los equipos del local antes de usarlos |
| Despliegue probado solo en `localhost` | Faltan un dominio público, su certificado y el envío de correo real |
| En una venta con anulaciones o cortesías, "Total" no las descuenta | El saldo sí. La pantalla y la confirmación de completar muestran el total anterior al ajuste (en el recorrido, 15750 con 11250 cobrados). Mostrar también el importe ajustado |
| Cada toque en un producto agrega una línea (RU-05-05) | Varias unidades quedan en líneas iguales; anularlas o reintegrarlas se hace línea por línea. Se puede editar la cantidad de una línea en lugar de repetir el toque |
| Dos solicitudes a `/auth` por cada carga de pantalla | Con `AUTH_RATE_LIMIT=20`, los equipos tras una misma IP admiten unas diez cargas por minuto en total |
| Una pestaña abierta durante una actualización | Puede necesitar recargarse |
| Defectos de la librería de componentes | Ver [defectos pendientes](roadmap.md#defectos-pendientes) |
| Fuera de alcance | Impresión (SF-04), modo sin conexión (SF-03), reportes históricos (SF-10) y actualización en tiempo real (SF-05) |
