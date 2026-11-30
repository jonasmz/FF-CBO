# SPEC-F02: Restaurante y empleados

**Depende de:** F01 · **Hito:** W2 · **Backend:** [spec 03](../../specs/03-administracion.md)
**Endpoints:** `/settings`, `/employees*`, `/users/{id}/employee` · **Cambio de API:** API-01

## Objetivo

Editar los datos del restaurante, administrar el personal y vincularlo con usuarios.

## Reglas

| ID | Regla |
|---|---|
| RU-02-01 | La moneda y la zona horaria de la configuración alimentan los formatos de toda la aplicación; se cargan al iniciar sesión |
| RU-02-02 | El nombre del restaurante se muestra en la barra superior |
| RU-02-03 | La zona horaria es de solo lectura |
| RU-02-04 | El vínculo se edita desde el usuario; ofrece solo empleados activos y permite desvincular |
| RU-02-05 | Un empleado inactivo se distingue en el listado y puede reactivarse |

## Diseño

| Área | Elementos |
|---|---|
| `core` | `AppSettings` leído de la API |
| `features/administration` | Configuración, listado y formulario de empleados |
| `features/identity` | Selector de empleado en usuarios |

## Etapas

### Etapa 1: configuración

- [x] **API-01:** `timeZone` (identificador IANA de `Restaurant:TimeZone`) en `GET /settings`; actualizar la spec 03.
- [x] `AppSettings` y pantalla de configuración.

**Hecho cuando (FX-02-01):** `maestros`. ADMIN cambia dirección y teléfono; guardar desde una segunda pestaña desactualizada avisa, recarga y no sobrescribe.

### Etapa 2: empleados

- [x] Listado paginado, alta, edición, activación y desactivación.

**Hecho cuando (FX-02-02):** `volumen`. El listado pagina los 28 empleados; repetir el código `E01` muestra el error junto al formulario; desactivar y reactivar a `E02` se refleja.

### Etapa 3: vínculo con usuarios

- [x] Vincular y desvincular desde usuarios.
- [x] Verificación `FX-02-03`.

**Hecho cuando (FX-02-03):** `maestros`. Vincular `E01` con el administrador informa que ya está vinculado; `E03` no se ofrece; se vincula `E02`. Verificación: el administrador tiene `E02` y `cajero@` conserva `E01`.

## Criterios de aceptación

- Importes y fechas usan la configuración leída.
- CASHIER no accede a `/admin`.
