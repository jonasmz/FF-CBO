# Revisión de cierre del MVP (H6)

Realizada el 2026-11-29 sobre el despliegue de `deploy/` levantado en una máquina local con Docker, dominio `localhost`, certificado interno de Caddy, secretos desechables y una base nueva. No se probó en un servidor con dominio público, certificado de Let's Encrypt ni un proveedor de correo real.

## Recorrido de punta a punta

Compra, apertura, venta, cobro, anulación, reintegro y cierre, con un usuario CASHIER dado de alta por correo: efectivo esperado 1020 sin diferencia, resultado de ventas 30 y stock 97. Queda como prueba en `EndToEndTests`.

## Operaciones simultáneas

Ráfagas de solicitudes lanzadas a la vez contra el despliegue.

| Escenario | Resultado |
|---|---|
| 10 aperturas de caja | 1 aceptada |
| 10 egresos de 30 con 100 en caja | 3 aceptados; quedan 10 |
| 10 aperturas de la misma mesa | 1 aceptada |
| 10 cobros de 30 sobre un saldo de 100 | 3 aceptados; saldo 10 |
| 10 veces completar la misma venta | 1 aceptada; un solo consumo |
| 20 ventas con ingredientes cruzados completadas a la vez | 20 aceptadas, sin interbloqueos |
| 6 anulaciones sobre una línea de 2 unidades | 2 aceptadas |
| 6 reintegros del total de una venta | 1 aceptado |
| Cobrar y cancelar la misma venta (10 veces) | Siempre se acepta solo una de las dos |
| 10 recepciones de la misma compra | 1 aceptada; un solo ingreso |
| 10 mermas de 3 sobre un stock de 10 | 10 aceptadas: el stock puede ser negativo (RN-05-04) y coincide con sus movimientos |
| 5 usos del mismo refresh token | 1 aceptado |
| Cierre de caja entre cobros y movimientos | El esperado guardado coincide con el recalculado; nada entra después del cierre |

Ninguna respuesta 5xx. Después se comprobó en la base: stock igual a la suma de movimientos, una sola caja abierta, ningún registro posterior a un cierre, ajustes y cobros dentro del total, reintegros dentro de lo cobrado y un asiento por venta completada.

**Orden de bloqueos** (revisado en el código): venta → caja → medios de pago o productos → ingredientes, estos por `id`. Las compras bloquean ingredientes y se protegen de la recepción doble con la versión de fila y un índice único. Un conflicto o interbloqueo se responde con 409.

## Esquema

Base creada con el script idempotente, aplicado dos veces: 27 migraciones, 33 tablas, sin triggers ni funciones. Frente al SQL v1.1 solo difieren las tablas de Identity (diferencias aprobadas en la [guía](guia-desarrollo.md#diferencias-aprobadas-respecto-del-sql-v11)) y la escritura del valor por defecto `0` como `0.0`.

## Seguridad

| Punto | Resultado |
|---|---|
| Permisos | 92 operaciones probadas sin token y como CASHIER: 6 anónimas, 49 solo ADMIN y 37 para ambos roles, como definen las specs. Un cajero no cancela solicitudes ajenas |
| Secretos | Ninguno encontrado en el historial de git; `.env`, certificados y copias excluidos del repositorio y de la imagen |
| Dependencias | `dotnet list package --vulnerable --include-transitive` sin hallazgos |
| Límite de solicitudes | Por IP real: un cliente agotado recibe 429 y otro sigue entrando; un `X-Forwarded-For` falso se ignora |
| IP en auditoría | La del cliente, no la del proxy |
| CORS | Cerrado salvo los orígenes declarados |
| HTTPS | Redirección 308, HSTS, `nosniff`, sin cabecera `Server`; cuerpos de más de 1 MB rechazados |
| Claves de protección de datos | Cifradas en la base; en producción la API no arranca sin certificado o con una clave errónea |
| Contenedor de la API | Usuario sin privilegios, sin capacidades y sin puertos publicados |
| Usuario de la base | La API usa un rol sin privilegios de superusuario: se le deniegan crear, alterar, borrar o vaciar tablas, las tablas temporales, el historial de migraciones, roles, bases, esquemas, programas y archivos del servidor. El recorrido y las operaciones simultáneas se repitieron con él, sin errores de permisos |
| OpenAPI y Scalar | Deshabilitados en producción |

Cambios hechos durante la revisión: cabeceras reenviadas solo desde proxies declarados, CORS configurable, cifrado de claves con certificado, cabecera `Server` eliminada y rol de base de datos propio para la API.

## Copia y restauración

Probado: copia con la API en marcha; restauración de un archivo dañado (la base no cambia); eliminación del volumen de PostgreSQL y restauración en la base vacía, con las 34 tablas idénticas a las de la copia, inicio de sesión correcto y un enlace de recuperación emitido antes de la copia todavía válido. Con el rol de la API se repitió sobre un volumen sin ese rol: `restore.sh` lo crea con los mismos permisos.

## Límites conocidos

Ninguno impide desplegar; conviene decidir sobre ellos.

| Límite | Efecto y posible mejora |
|---|---|
| Copias manuales, locales y sin cifrar | Programarlas, cifrarlas y enviarlas fuera del servidor |
| Red solo IPv4 | Con registro AAAA, o desde el propio servidor, los clientes aparecen con la IP de la puerta de enlace |
| Límite solo en `/auth`, por IP | Los equipos tras una misma IP comparten el cupo (`AUTH_RATE_LIMIT`) |
| Desactivar un usuario no invalida su access token | Sigue válido hasta vencer (15 minutos) |
| Sin rotación del certificado de claves | Cambiarlo requiere admitir el certificado anterior en el código |
| Los conflictos esperados se registran como `Error` | Las aperturas o recepciones simultáneas generan registros de EF Core aunque respondan 409 |
| Sin monitoreo ni alertas | Vigilar `/health/ready`, el disco y el resultado de las copias |
