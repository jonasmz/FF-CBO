# SPEC-F08: Auditoría y panel de inicio

**Depende de:** F06 · **Hito:** W5 · **Backend:** [spec 02](../../specs/02-auditoria.md)
**Endpoints:** `/audit-events*`, `/users`, `/sales`, `/adjustments`, `/refunds`, `/cash-sessions*`

## Objetivo

Consultar quién hizo qué y ver de un vistazo el estado de la operación.

## Reglas

| ID | Regla |
|---|---|
| RU-08-01 | La auditoría es solo para ADMIN, con filtros por usuario, entidad, tipo, operación y fechas, guardados en la URL |
| RU-08-02 | El detalle compara valores anteriores y nuevos, muestra metadatos y permite filtrar por la misma operación o entidad |
| RU-08-03 | El contenido de los eventos se muestra como texto, nunca como HTML |
| RU-08-04 | El panel de ambos roles muestra caja abierta o cerrada, ventas abiertas y su saldo, y accesos a salón y caja |
| RU-08-05 | ADMIN ve además ajustes y reintegros pendientes, y el efectivo esperado y el resultado de ventas de la caja abierta |
| RU-08-06 | El panel usa solo datos actuales (SF-10) y se actualiza al entrar y al volver a la pestaña |

## Diseño

| Área | Elementos |
|---|---|
| `features/audit` | Listado, filtros y detalle |
| `features/home` | Tarjetas por rol, bajo el indicador de disponibilidad de la API (F00) |
| `features/reversals` | La bandeja guarda en la URL la pestaña (`tab`) y el estado (`status`) |

## Etapas

### Etapa 1: auditoría

- [x] Listado paginado, filtros y detalle.

**Hecho cuando (FX-08-01):** `reversas`. El tipo `sales.completed` devuelve 2 eventos; desde un evento se llega a los de su misma operación; `cajero@` no accede.

### Etapa 2: panel de inicio

- [x] Tarjetas, con enlace a cada pantalla filtrada.

**Hecho cuando (FX-08-02):** `reversas`. ADMIN ve 1 venta abierta con saldo 5500, 1 ajuste y 1 reintegro pendientes, efectivo esperado 24000 y resultado 19200; `cajero@` ve solo lo de ambos roles.

## Criterios de aceptación

- El panel no hace solicitudes que el rol tenga prohibidas.
