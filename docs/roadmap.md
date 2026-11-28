# Roadmap del MVP

El orden respeta las dependencias entre módulos. Cada hito termina con algo ejecutable y probado. No incluye fechas ni estimaciones.

## Hitos

| Hito | Objetivo | Specs | Entregable |
|---|---|---|---|
| **H1. Plataforma** | Base técnica, acceso y trazabilidad | 00, 01, 02 | Un usuario inicia sesión y sus acciones quedan auditadas |
| **H2. Datos maestros** | Configurar el restaurante | 03, 04 | Empleados, menú y mesas administrables |
| **H3. Inventario** | Controlar insumos y abastecimiento | 05, 06 | Recetas cargadas y compras que ingresan stock |
| **H4. Operación** | Vender y cobrar | 07, 08 | Jornada completa: abrir caja, vender, cobrar, cerrar |
| **H5. Reversas** | Corregir ventas con control | 09 | Anulaciones, cortesías y reintegros aprobados por ADMIN |
| **H6. Cierre del MVP** | Dejarlo listo para producción | — | Versión desplegable |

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
  - [ ] Etapa 1: solución y reglas de arquitectura
  - [ ] Etapa 2: persistencia y entorno local
  - [ ] Etapa 3: API transversal y Scalar
  - [ ] Etapa 4: integración continua
- **[01 Identidad y acceso](specs/01-identidad-acceso.md)**
  - [ ] Etapa 1: Identity, roles y administrador inicial
  - [ ] Etapa 2: inicio de sesión con JWT
  - [ ] Etapa 3: refresh tokens
  - [ ] Etapa 4: recuperación y cambio de contraseña
  - [ ] Etapa 5: administración de usuarios
- **[02 Auditoría](specs/02-auditoria.md)**
  - [ ] Etapa 1: registro de eventos
  - [ ] Etapa 2: eventos de identidad
  - [ ] Etapa 3: consulta

### H2. Datos maestros

- **[03 Restaurante y empleados](specs/03-administracion.md)**
  - [ ] Etapa 1: configuración del restaurante
  - [ ] Etapa 2: empleados
  - [ ] Etapa 3: vínculo entre usuario y empleado
- **[04 Catálogo y mesas](specs/04-catalogo-mesas.md)**
  - [ ] Etapa 1: categorías
  - [ ] Etapa 2: productos
  - [ ] Etapa 3: mesas

### H3. Inventario

- **[05 Inventario y recetas](specs/05-inventario-recetas.md)**
  - [ ] Etapa 1: ingredientes
  - [ ] Etapa 2: movimientos de stock
  - [ ] Etapa 3: recetas
- **[06 Proveedores y compras](specs/06-compras.md)**
  - [ ] Etapa 1: proveedores
  - [ ] Etapa 2: órdenes de compra
  - [ ] Etapa 3: recepción

### H4. Operación

- **[07 Caja y medios de pago](specs/07-caja.md)**
  - [ ] Etapa 1: medios de pago
  - [ ] Etapa 2: apertura de caja
  - [ ] Etapa 3: movimientos manuales
  - [ ] Etapa 4: arqueo y cierre
- **[08 Ventas](specs/08-ventas.md)**
  - [ ] Etapa 1: apertura y líneas de venta
  - [ ] Etapa 2: descuentos
  - [ ] Etapa 3: cobros
  - [ ] Etapa 4: completar venta
  - [ ] Etapa 5: cancelación y consultas

### H5. Reversas

- **[09 Anulaciones, cortesías y reintegros](specs/09-anulaciones-reintegros.md)**
  - [ ] Etapa 1: solicitud de ajustes
  - [ ] Etapa 2: confirmación e integración con la venta
  - [ ] Etapa 3: reintegros
  - [ ] Etapa 4: arqueo completo y resultado de ventas

### H6. Cierre del MVP

- [ ] Prueba de punta a punta: compra, apertura, venta, cobro, anulación, reintegro y cierre
- [ ] Pruebas de concurrencia sobre stock, caja y ventas
- [ ] Comparación del esquema migrado con el SQL v1.1 y sus diferencias aprobadas
- [ ] Revisión de seguridad: permisos por endpoint, secretos, límites de solicitudes, CORS y HTTPS
- [ ] Imagen de contenedor de la API y configuración por entorno
- [ ] Script de migración idempotente y procedimiento de despliegue
- [ ] Copia de seguridad y restauración de PostgreSQL probadas
- [ ] Claves de protección de datos persistidas y cifradas en producción

## Decisiones pendientes antes de cada hito

| Antes de | Validar supuestos |
|---|---|
| H3 | S-01, S-03 |
| H4 | S-02, S-04, S-05, **S-06** |
| H5 | S-07 a S-10 |

El detalle está en la [guía de desarrollo](guia-desarrollo.md#9-supuestos-a-validar).

## Fuera del MVP

Impuestos y facturación fiscal, vuelto persistido, versiones de recetas, recepción parcial de compras, varias sucursales e interfaz de usuario (este plan cubre solo la API).
