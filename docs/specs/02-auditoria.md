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

Los inicios de sesión fallidos se registran siempre; la respuesta no revela si la cuenta existe.

## Diseño

| Capa | Elementos |
|---|---|
| Domain | `AuditErrors` |
| Application | `IAuditWriter`, `AuditEntry`, `AuditActor`, `IOperationContext`, `AuditQueries`, `IAuditEventReader` |
| Infrastructure | Escritor sobre `audit_events` (`JSONB`), contexto de IP y agente de usuario |
| Api | Endpoint de consulta, generación de `operation_id` |

La auditoría es explícita: cada caso de uso declara qué evento escribe y qué valores incluye. No se capturan cambios automáticamente.

## Eventos de identidad

Todos refieren a la entidad `user`, salvo `identity.role_created` (`role`).

| Evento | Cuándo | Actor | Datos |
|---|---|---|---|
| `identity.role_created` | Carga inicial de roles | `SYSTEM` | Nombre |
| `identity.user_created` | Alta o administrador inicial | ADMIN o `SYSTEM` | Correo, rol y estado |
| `identity.user_updated` | Cambio de correo o rol | ADMIN | Correo, rol y estado, antes y después |
| `identity.user_activated`, `identity.user_deactivated` | Cambio de estado | ADMIN | Estado, antes y después |
| `identity.logged_in` | Inicio de sesión | Usuario | Sesión |
| `identity.login_failed` | Inicio de sesión rechazado | Usuario de la cuenta con ese correo, o `SYSTEM` si no existe | Entidad: esa cuenta; sin datos |
| `identity.session_refreshed` | Renovación | Usuario | Sesión |
| `identity.logged_out` | Cierre de sesión | Usuario | Sesión |
| `identity.refresh_token_reused` | Uso de un token ya rotado | `SYSTEM` | Sesión |
| `identity.session_revoked` | Renovación con una sesión vencida o de un usuario inactivo | `SYSTEM` | Sesión y motivo (`EXPIRED`, `USER_INACTIVE`) |
| `identity.account_locked` | Un intento fallido bloquea la cuenta | `SYSTEM` | — |
| `identity.password_changed` | Cambio de contraseña | Usuario | — |
| `identity.password_change_failed` | Contraseña actual errónea o cuenta bloqueada | Usuario | — |
| `identity.password_reset` | Restablecimiento con el enlace | Usuario | — |

- La sesión se identifica con `metadata.sessionId`, la familia de refresh tokens; nunca con un token.
- Las revocaciones que provoca un cambio de contraseña, rol o estado no agregan eventos: las explica el de la operación.
- No generan evento las solicitudes que no cambian estado (pedir la recuperación, repetir un cierre de sesión o una edición sin cambios), salvo los inicios de sesión fallidos.
- El inicio de sesión fallido no guarda el correo enviado ni la contraseña: el registro no se puede borrar y ese campo puede contener datos sensibles. Si el correo pertenece a una cuenta, el evento la identifica por su id y la consulta muestra su correo.

## Persistencia

Según el SQL de referencia: `metadata` con valor por defecto `{}`, clave foránea a `users` con `SET NULL` y los tres índices.

## API

| Método y ruta | Descripción | Acceso |
|---|---|---|
| `GET /api/v1/audit-events` | Filtros por usuario, entidad, tipo, operación y fechas | ADMIN |
| `GET /api/v1/audit-events/{id}` | Detalle | ADMIN |

El listado es paginado y devuelve los eventos del más reciente al más antiguo. Los filtros son opcionales y combinables:

| Parámetro | Filtra por |
|---|---|
| `userId` | Usuario autor (no la entidad afectada) |
| `entityType`, `entityId` | Entidad afectada; `entityId` requiere `entityType` (400 `audit.entity_type_required`) |
| `eventType` | Tipo de evento exacto |
| `operationId` | Operación |
| `from`, `to` | Fecha y hora ISO 8601: desde `from` incluido y antes de `to`. Sin zona se toma UTC; `from` debe ser anterior a `to` (400 `audit.invalid_date_range`) |

Un evento inexistente responde 404 `audit.event_not_found`.

## Etapas

### Etapa 1: registro de eventos

- [x] Puerto, modelo y migración.
- [x] Escritor integrado a la unidad de trabajo.

**Hecho cuando:** el evento se guarda en la misma transacción que la operación.

### Etapa 2: eventos de identidad

- [x] Auditar sesión, bloqueo, reutilización de token, contraseña y cambios de usuarios.
- [x] Revisar que no se persistan datos sensibles.

**Hecho cuando:** cada operación de la spec 01 que cambia estado deja su evento.

### Etapa 3: consulta

- [x] Consulta paginada con filtros, apoyada en los índices.

**Hecho cuando:** un ADMIN reconstruye el historial de una entidad y un CASHIER recibe 403.

## Criterios de aceptación

- Cada spec posterior lista y registra sus eventos.
