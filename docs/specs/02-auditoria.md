# SPEC-02: Auditoría

**Depende de:** 01 · **Hito:** H1 · **Tablas:** `audit_events`

## Objetivo

Registrar quién hizo qué, cuándo y sobre qué entidad, para que los módulos siguientes lo usen desde el principio.

## Alcance

Incluye escritura y consulta de eventos. No incluye reportes analíticos, exportación ni depuración automática.

## Reglas de negocio

| ID | Regla |
|---|---|
| RN-02-01 | El evento se guarda en la misma transacción que la operación auditada |
| RN-02-02 | Los eventos no se modifican ni se eliminan desde la aplicación |
| RN-02-03 | Los eventos de una misma operación comparten `operation_id` |
| RN-02-04 | `actor_type` es `USER` o `SYSTEM` |
| RN-02-05 | Nunca se guardan contraseñas, hashes, tokens ni claves |
| RN-02-06 | `event_type` usa el formato `modulo.accion` (`sales.completed`) |

Los inicios de sesión fallidos se registran con actor `SYSTEM` y sin revelar si la cuenta existe.

## Diseño

| Capa | Elementos |
|---|---|
| Application | `IAuditWriter`, `AuditEntry`, `AuditActor`, `IOperationContext`, consulta de eventos |
| Infrastructure | Escritor sobre `audit_events` (`JSONB`), contexto de IP y agente de usuario |
| Api | Endpoint de consulta, generación de `operation_id` |

La auditoría es explícita: cada caso de uso declara qué evento escribe y qué valores incluye. No se capturan cambios automáticamente.

## Persistencia

Según el SQL de referencia: `metadata` con valor por defecto `{}`, clave foránea a `users` con `SET NULL` y los tres índices.

## API

| Método y ruta | Descripción | Acceso |
|---|---|---|
| `GET /api/v1/audit-events` | Filtros por usuario, entidad, tipo, operación y fechas | ADMIN |
| `GET /api/v1/audit-events/{id}` | Detalle | ADMIN |

## Etapas

### Etapa 1: registro de eventos

- [x] Puerto, modelo y migración.
- [x] Escritor integrado a la unidad de trabajo.

**Hecho cuando:** el evento se guarda en la misma transacción que la operación.

### Etapa 2: eventos de identidad

- [ ] Auditar sesión, bloqueo, reutilización de token, contraseña y cambios de usuarios.
- [ ] Revisar que no se persistan datos sensibles.

**Hecho cuando:** cada operación de la spec 01 que cambia estado deja su evento.

### Etapa 3: consulta

- [ ] Consulta paginada con filtros, apoyada en los índices.

**Hecho cuando:** un ADMIN reconstruye el historial de una entidad y un CASHIER recibe 403.

## Criterios de aceptación

- Cada spec posterior lista y registra sus eventos.
