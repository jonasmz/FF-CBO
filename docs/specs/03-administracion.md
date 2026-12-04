# SPEC-03: Restaurante y empleados

**Depende de:** 02 · **Hito:** H2
**Tablas:** `restaurant_settings`, `employees`, columna `users.employee_id`

## Objetivo

Administrar los datos del restaurante y su personal.

## Alcance

Incluye configuración única, empleados y su vínculo con usuarios. No incluye sucursales, turnos ni liquidaciones.

## Reglas de negocio

| ID | Regla |
|---|---|
| RN-03-01 | Existe una única configuración (`id = 1`) |
| RN-03-02 | La moneda es un código de 3 letras; por defecto `ARS` |
| RN-03-08 | `requiresReversalApproval` (por defecto `true`, obligatorio al editar) indica si las anulaciones, cortesías y reintegros esperan la aprobación de un ADMIN (spec 09, RN-09-02) |
| RN-03-03 | El código de empleado es opcional y único |
| RN-03-04 | Los empleados no se eliminan: se desactivan |
| RN-03-05 | Un empleado se vincula como máximo con un usuario, y un usuario con un empleado |
| RN-03-06 | Un empleado puede existir sin usuario, y un usuario sin empleado |
| RN-03-07 | Un empleado inactivo no puede asignarse a operaciones nuevas |

Desactivar un empleado no desactiva su usuario; se hace por separado.

La configuración se carga al arrancar con el nombre `Buena Onda` y la moneda `ARS`; el arranque no modifica una existente. La moneda se guarda en mayúsculas. La actualización reemplaza todos los datos y exige la versión leída (409 `settings.modified`); si no cambia nada, no se registra auditoría.

La lectura y la actualización devuelven además `timeZone`, el identificador IANA de `Restaurant:TimeZone`; es de solo lectura (cambio API-01 del [frontend](../frontend/specs/F02-administracion.md)).

La edición de un empleado sigue el mismo criterio (409 `employees.modified`); un código repetido responde 409 `employees.code_taken` y distingue mayúsculas, como la referencia. El listado se pagina y se ordena por apellido y nombre. CASHIER recibe `phone` sin valor, y un empleado inactivo le responde 404. La reactivación se audita como `employees.updated`.

El vínculo se envía como `{ "employeeId": 5 }`: el campo es obligatorio y `null` desvincula. Un empleado nuevo reemplaza al vinculado antes, y repetir el vínculo no produce cambios. Un empleado vinculado con otro usuario responde 409 `employees.already_linked`; uno inactivo, 422 `employees.inactive` (RN-03-07). Desactivar un empleado conserva su vínculo. La respuesta de usuarios incluye `employeeId`, y vincular cambia su `version`.

## Diseño

| Capa | Elementos |
|---|---|
| Domain | `RestaurantSettings`, `Employee` |
| Application | Leer y actualizar configuración; alta, edición, consulta y estado de empleados; vincular usuario |
| Puertos | `IRestaurantSettingsRepository`, `IEmployeeRepository` |
| Infrastructure | Mapeos, repositorios y carga inicial de la configuración |

**Auditoría:** `settings.updated`, `employees.created`, `employees.updated`, `employees.deactivated`, `users.employee_linked`, `users.employee_unlinked`.

## API

| Método y ruta | Acceso |
|---|---|
| `GET /api/v1/settings` | Autenticado |
| `PUT /api/v1/settings` | ADMIN |
| `GET /api/v1/employees`, `GET /api/v1/employees/{id}` | Autenticado (CASHIER: solo activos y sin datos de contacto) |
| `POST /api/v1/employees`, `PUT /api/v1/employees/{id}` | ADMIN |
| `POST /api/v1/employees/{id}/activate`, `/deactivate` | ADMIN |
| `PUT /api/v1/users/{id}/employee` | ADMIN |

## Etapas

### Etapa 1: configuración del restaurante

- [x] Dominio, migración con la restricción de fila única y carga inicial idempotente.
- [x] Endpoints de lectura y actualización.

**Hecho cuando:** la configuración existe tras el arranque y no puede crearse una segunda.

### Etapa 2: empleados

- [x] Dominio, migración, casos de uso y endpoints.

**Hecho cuando:** se administran empleados y un código repetido devuelve 409.

### Etapa 3: vínculo entre usuario y empleado

- [x] Migración de `users.employee_id`, única y con `RESTRICT`.
- [x] Caso de uso para vincular y desvincular.

**Hecho cuando:** vincular un empleado ya vinculado devuelve 409.

## Criterios de aceptación

- El esquema de las tres estructuras coincide con la referencia.
- Reglas, permisos y auditoría verificados.
