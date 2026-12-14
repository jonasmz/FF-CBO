# Roadmap del MVP

El orden respeta las dependencias entre módulos. Cada spec se desarrolla en su rama y se integra en `main` cuando está terminada y funcional, según el [método de trabajo](guia-desarrollo.md#7-método-de-trabajo). No incluye fechas ni estimaciones.

## Hitos

| Hito | Objetivo | Specs | Entregable |
|---|---|---|---|
| **H1. Plataforma** | Base técnica, acceso y trazabilidad | 00, 01, 02 | Un usuario inicia sesión y sus acciones quedan auditadas |
| **H2. Datos maestros** | Configurar el restaurante | 03, 04 | Empleados, menú y mesas administrables |
| **H3. Inventario** | Controlar insumos y abastecimiento | 05, 06 | Recetas cargadas y compras que ingresan stock |
| **H4. Operación** | Vender y cobrar | 07, 08 | Jornada completa: abrir caja, vender, cobrar, cerrar |
| **H5. Reversas** | Corregir ventas con control | 09 | Anulaciones, cortesías y reintegros aprobados por ADMIN |
| **H6. Cierre del MVP** | Dejarlo listo para producción | — | Versión desplegable |
| **H7. Reportes** | Informes de la operación | 11 | Ventas, cobros y deudas con tendencias, exportables a Excel y PDF |

## Dependencias

```
00 ─▶ 01 ─▶ 02 ─┬─▶ 03 ─┬─▶ 05 ─┬─▶ 06
                ├─▶ 04 ─┘       │
                └─▶ 07 ─────────┴─▶ 08 ─▶ 09
                    (08 también usa 03 y 04)
```

Pueden avanzar en paralelo: 03 y 04; 07 respecto de 05 y 06; 06 respecto de 08.

## Avance

### H1. Plataforma

- **[00 Fundamentos](specs/00-fundamentos.md)**
  - [x] Etapa 1: solución y reglas de arquitectura
  - [x] Etapa 2: persistencia y entorno local
  - [x] Etapa 3: API transversal y Scalar
  - [x] Etapa 4: arranque documentado
  - [x] Integrada en `main` (rama `spec/00-fundamentos`)
- **[01 Identidad y acceso](specs/01-identidad-acceso.md)**
  - [x] Etapa 1: Identity, roles y administrador inicial
  - [x] Etapa 2: inicio de sesión con JWT
  - [x] Etapa 3: refresh tokens
  - [x] Etapa 4: recuperación y cambio de contraseña
  - [x] Etapa 5: administración de usuarios
  - [x] Integrada en `main` (rama `spec/01-identidad-acceso`)
- **[02 Auditoría](specs/02-auditoria.md)**
  - [x] Etapa 1: registro de eventos
  - [x] Etapa 2: eventos de identidad
  - [x] Etapa 3: consulta
  - [x] Integrada en `main` (rama `spec/02-auditoria`)

### H2. Datos maestros

- **[03 Restaurante y empleados](specs/03-administracion.md)**
  - [x] Etapa 1: configuración del restaurante
  - [x] Etapa 2: empleados
  - [x] Etapa 3: vínculo entre usuario y empleado
  - [x] Integrada en `main` (rama `spec/03-administracion`)
- **[04 Catálogo y mesas](specs/04-catalogo-mesas.md)**
  - [x] Etapa 1: categorías
  - [x] Etapa 2: productos
  - [x] Etapa 3: mesas
  - [x] Integrada en `main` (rama `spec/04-catalogo-mesas`)

### H3. Inventario

- **[05 Inventario y recetas](specs/05-inventario-recetas.md)**
  - [x] Etapa 1: ingredientes
  - [x] Etapa 2: movimientos de stock
  - [x] Etapa 3: recetas
  - [x] Integrada en `main` (rama `spec/05-inventario-recetas`)
- **[06 Proveedores y compras](specs/06-compras.md)**
  - [x] Etapa 1: proveedores
  - [x] Etapa 2: órdenes de compra
  - [x] Etapa 3: recepción
  - [x] Integrada en `main` (rama `spec/06-compras`)

### H4. Operación

- **[07 Caja y medios de pago](specs/07-caja.md)**
  - [x] Etapa 1: medios de pago
  - [x] Etapa 2: apertura de caja
  - [x] Etapa 3: movimientos manuales
  - [x] Etapa 4: arqueo y cierre
  - [x] Integrada en `main` (rama `spec/07-caja`)
- **[08 Ventas](specs/08-ventas.md)**
  - [x] Etapa 1: apertura y líneas de venta
  - [x] Etapa 2: descuentos
  - [x] Etapa 3: cobros
  - [x] Etapa 4: completar venta
  - [x] Etapa 5: cancelación y consultas
  - [x] Integrada en `main` (rama `spec/08-ventas`)

### H5. Reversas

- **[09 Anulaciones, cortesías y reintegros](specs/09-anulaciones-reintegros.md)**
  - [x] Etapa 1: solicitud de ajustes
  - [x] Etapa 2: confirmación e integración con la venta
  - [x] Etapa 3: reintegros
  - [x] Etapa 4: arqueo completo y resultado de ventas
  - [x] Integrada en `main` (rama `spec/09-anulaciones-reintegros`)

### H6. Cierre del MVP

Detalle en la [revisión de cierre](revision-cierre.md) y el [despliegue](despliegue.md).

- [x] Recorrido de punta a punta: compra, apertura, venta, cobro, anulación, reintegro y cierre
- [x] Revisión manual de operaciones simultáneas sobre stock, caja y ventas
- [x] Comparación del esquema migrado con el SQL v1.1 y sus diferencias aprobadas
- [x] Revisión de seguridad: permisos por endpoint, secretos, límites de solicitudes (con la IP real tras un proxy), CORS y HTTPS
- [x] Imagen de contenedor de la API y configuración por entorno
- [x] Script de migración idempotente y procedimiento de despliegue
- [x] Copia de seguridad y restauración de PostgreSQL probadas
- [x] Claves de protección de datos persistidas y cifradas en producción

### H7. Reportes

- **[11 Reportes operativos](specs/11-reportes.md)**
  - [x] Etapa 1: herramientas y generadores base (falta confirmar la apertura en LibreOffice con el libro de la etapa 6)
  - [x] Etapa 2: ventas ampliadas y tendencias
  - [x] Etapa 3: cobros y deudas
  - [x] Etapa 4: ventas y cobros
  - [x] Etapa 5: caja, compras y margen
  - [ ] Etapa 6: Excel integral
  - [ ] Etapa 7: PDF
  - [ ] Etapa 8: rango con fecha y hora (rama `spec/11-rango-con-hora`)
  - [ ] Integrada en `main` (rama `spec/11-reportes`)

## Posteriores al MVP

- **[10 Combos](specs/10-combos.md)**
  - [x] Etapa 1: combos en el catálogo
  - [x] Etapa 2: combos en la venta
  - [x] Etapa 3: reversas y cierre
  - [x] Integrada en `main` (rama `spec/10-combos`)

## Decisiones pendientes antes de cada hito

| Antes de | Validar supuestos |
|---|---|
| H3 | S-01 (S-03 confirmado) |
| H4 | Confirmados: S-02, S-04, S-05 y S-06 |
| H5 | Confirmados: S-07 a S-10 |
| H7 | S-11 a S-15 |

El detalle está en la [guía de desarrollo](guia-desarrollo.md#9-supuestos-a-validar).

## Fuera del MVP

Impuestos y facturación fiscal, vuelto persistido, versiones de recetas, recepción parcial de compras, y varias sucursales. La interfaz web tiene su propio [roadmap](frontend/roadmap.md).
