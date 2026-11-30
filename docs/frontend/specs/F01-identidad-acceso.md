# SPEC-F01: Identidad y acceso

**Depende de:** F00 · **Hito:** W1 · **Backend:** [spec 01](../../specs/01-identidad-acceso.md)
**Endpoints:** `/auth/*`, `/users*`

## Objetivo

Iniciar y mantener sesiones seguras, mostrar a cada rol lo que puede usar y administrar usuarios.

## Alcance

Incluye inicio y cierre de sesión, renovación, recuperación y cambio de contraseña, guardas por rol y administración de usuarios.
El vínculo entre usuario y empleado va en F02.

## Reglas

| ID | Regla |
|---|---|
| RU-01-01 | El access token se guarda en memoria; el refresh token, en `localStorage` (SF-01) |
| RU-01-02 | Hay una sola renovación en curso, también entre pestañas: se toma un bloqueo (Web Locks) y dentro se vuelve a leer el token guardado. Reutilizar un token cierra todas las sesiones de la familia |
| RU-01-03 | Ante un 401 fuera de `/auth/login` y `/auth/refresh`, se renueva una vez y se repite la solicitud una vez. La API rechaza antes de ejecutar, así que es seguro también en escrituras. `/auth/forgot-password` y `/auth/reset-password`, anónimas, tampoco renuevan: una sesión vencida no debe impedirlas |
| RU-01-04 | Se renueva por anticipado si el access token vence en menos de 30 segundos |
| RU-01-05 | Un 401 al renovar borra la sesión y lleva al inicio de sesión, conservando la ruta pedida. Un error de red, 429 o 5xx conserva la sesión y muestra el error |
| RU-01-06 | Cerrar sesión llama a `/auth/logout` y borra la sesión local aunque falle |
| RU-01-07 | Iniciar o cerrar sesión en una pestaña se refleja en las demás |
| RU-01-08 | La ruta de retorno solo admite rutas internas |
| RU-01-09 | Menú y rutas se filtran por el rol de `/auth/me`, según la [navegación](../guia.md#6-navegación-por-rol); un 403 muestra un aviso |
| RU-01-10 | El inicio de sesión y la recuperación no revelan si el correo existe |
| RU-01-11 | Los formularios de contraseña indican la política (10 caracteres, mayúscula, minúscula y número) y piden repetirla |
| RU-01-12 | La pantalla de restablecimiento lee `email` y `token` de la URL y los quita de la barra de direcciones |
| RU-01-13 | Cambiar la contraseña cierra la sesión actual: se informa y se vuelve al inicio de sesión |
| RU-01-14 | `/auth/me` se pide solo al iniciar sesión y al abrir la aplicación: `/auth` admite 20 solicitudes por minuto y por IP, compartidas por los equipos del local |
| RU-01-15 | Cambiar el rol propio o desactivar la propia cuenta cierra la sesión local, porque la API ya la revocó. Cambiar el correo propio actualiza el que se muestra |

El bloqueo entre pestañas exige contexto seguro (HTTPS o `localhost`). Sin él, la renovación es única solo dentro de cada pestaña.

## Diseño

| Área | Elementos |
|---|---|
| `core/auth` | `SessionStore`, `AuthService`, `TokenRefresher`, interceptor de autenticación, guardas `authenticated`, `role` y `anonymous` (no se inicia sesión sobre otra abierta) |
| `features/identity` | Inicio de sesión, recuperación, restablecimiento, cambio de contraseña, usuarios |

## Etapas

### Etapa 1: inicio y cierre de sesión

- [x] Pantallas sobre el diseño de acceso de la plantilla, `/auth/me`, usuario y salida en la barra superior.

**Hecho cuando (FX-01-01):** `identidad`. ADMIN y `cajero@` entran y salen; una contraseña errónea y `baja@` muestran el mismo mensaje; recargar conserva la sesión.

### Etapa 2: renovación, guardas y menú

- [x] `TokenRefresher` e interceptor (RU-01-02 a RU-01-07).
- [x] Guardas y menú por rol.
- [x] Prueba: varias solicitudes con el token vencido generan una sola renovación.

**Hecho cuando (FX-01-02):** `identidad`, con la API arrancada con `Jwt__AccessTokenMinutes=1`. Dos pestañas siguen operando pasados dos minutos; salir en una cierra la otra; `cajero@` no ve Usuarios y al escribir su ruta obtiene "sin permiso".

### Etapa 3: recuperación y cambio de contraseña

- [x] Pantallas de recuperación, restablecimiento y cambio.
- [x] `Auth:PasswordResetUrl` de desarrollo en `appsettings.Development.json` y README: `http://localhost:4200/auth/reset-password`.

**Hecho cuando (FX-01-03):** `identidad`, con `Jwt__AccessTokenMinutes=1`. `cajero@` pide el enlace, lo abre desde Mailpit y define otra contraseña; reutilizar el enlace muestra que no es válido; la sesión abierta antes deja de renovarse.

### Etapa 4: usuarios

- [x] Listado, alta con rol, edición, activación y desactivación.
- [x] Verificación `FX-01-04`.

**Hecho cuando (FX-01-04):** `identidad`. ADMIN crea `nuevo@fixtures.local` como CASHIER, quien define su contraseña y entra; un correo repetido y desactivar al único ADMIN muestran su error. Verificación: `nuevo@` activo, con contraseña y rol CASHIER.

## Criterios de aceptación

- Ningún token aparece en la URL, la consola ni los mensajes de error.
- Cada rol ve solo sus secciones.
