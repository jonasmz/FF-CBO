# SPEC-01: Identidad y acceso

**Depende de:** 00 · **Hito:** H1
**Tablas:** `users`, `roles`, `user_roles`, `user_claims`, `role_claims`, `user_logins`, `user_tokens`, `refresh_tokens`, `data_protection_keys`

## Objetivo

Autenticar usuarios con ASP.NET Core Identity y JWT, mantener sesiones con refresh tokens y permitir recuperar la contraseña.

## Alcance

Incluye inicio y cierre de sesión, renovación, recuperación y cambio de contraseña, roles `ADMIN` y `CASHIER` y administración de usuarios.
No incluye registro público, proveedores externos, doble factor ni passkeys.

## Reglas de negocio

| ID | Regla |
|---|---|
| RN-01-01 | No hay registro público: solo ADMIN crea usuarios |
| RN-01-02 | El email es único sin distinguir mayúsculas |
| RN-01-03 | Cada usuario tiene exactamente un rol |
| RN-01-04 | Un usuario inactivo no puede iniciar sesión ni renovar tokens |
| RN-01-05 | Tras 5 intentos fallidos la cuenta se bloquea 15 minutos (configurable) |
| RN-01-06 | El access token dura 15 minutos; el refresh token, 7 días |
| RN-01-07 | Del refresh token se guarda solo el hash |
| RN-01-08 | Cada uso de un refresh token lo revoca y emite otro de la misma familia |
| RN-01-09 | Reutilizar un token ya rotado revoca toda la familia |
| RN-01-10 | Cambiar o restablecer la contraseña, desactivar el usuario o cambiar su rol revoca sus refresh tokens |
| RN-01-11 | Las respuestas de inicio de sesión y recuperación no revelan si el email existe |
| RN-01-12 | El enlace de recuperación vence en 1 hora y deja de servir al cambiar la contraseña |
| RN-01-13 | Siempre queda al menos un ADMIN activo |
| RN-01-14 | Se envía como mucho un correo de recuperación por cuenta cada 5 minutos; la respuesta no cambia cuando se omite |

Un access token ya emitido sigue siendo válido hasta vencer, incluso tras desactivar al usuario.

## Diseño

| Capa | Elementos |
|---|---|
| Domain | `UserId`, `Role`, `RefreshToken` (estado, rotación, revocación) |
| Application | `Login`, `RefreshSession`, `Logout`, `ForgotPassword`, `ResetPassword`, `ChangePassword`, gestión de usuarios |
| Puertos | `IIdentityService`, `IAccessTokenIssuer`, `IRefreshTokenGenerator`, `IRefreshTokenRepository`, `IEmailSender`, `ICurrentUser` |
| Infrastructure | `AppUser : IdentityUser<long>`, `AppRole : IdentityRole<long>`, emisor JWT, SMTP, protección de datos |
| Api | Endpoints, JWT Bearer, políticas de autorización, limitación de solicitudes |

Decisiones:

- `AddIdentityCore` con roles, stores de EF Core y proveedores de tokens por defecto. No se usa `MapIdentityApi`, porque no emite JWT.
- El inicio de sesión comprueba la contraseña contabilizando fallos para el bloqueo.
- Una cuenta bloqueada responde 401 con el mismo mensaje que las credenciales inválidas; superar el límite de solicitudes responde 429.
- Claims del JWT: `sub`, `email`, `role`, `jti`. Se validan emisor, audiencia, firma y vencimiento.
- El refresh token es un valor aleatorio criptográfico (al menos 32 bytes) y se guarda como SHA-256.
- La rotación es atómica: las operaciones sobre las sesiones de un usuario bloquean su fila, así que de varias solicitudes simultáneas con el mismo token solo una lo rota; las demás cuentan como reutilización y revocan la familia. El cliente debe renovar de a una solicitud por vez.
- Cada rotación emite un token con 7 días propios: la sesión dura mientras se renueve.
- Un refresh token inexistente, usado, vencido o de un usuario inactivo responde 401 `identity.invalid_refresh_token` y, si existe, revoca su familia. El bloqueo por intentos fallidos no impide renovar.
- `logout` recibe el refresh token en el cuerpo (el access token no identifica la familia). Responde 204 aunque el token no exista o sea de otro usuario, sin tocarlo.
- Todos los endpoints exigen autenticación por defecto; los anónimos se declaran explícitamente. Por eso una ruta inexistente responde 401 sin token y 404 con él.
- El access token se firma con HMAC-SHA256 (clave de al menos 32 bytes) y se valida sin tolerancia de reloj.
- El inicio de sesión bloquea la fila del usuario, para que los intentos simultáneos cuenten para el bloqueo.
- `/auth` admite 20 solicitudes por minuto y por dirección IP (configurable); el 429 incluye `Retry-After`. Detrás de un proxy habrá que configurar los encabezados reenviados (H6).
- Contraseñas: al menos 10 caracteres, con mayúscula, minúscula y número; el símbolo no es obligatorio.
- Los roles y el administrador inicial se cargan al arrancar. La API no arranca si la base no está disponible o migrada.
- El administrador de `Seed:AdminEmail` se crea solo si no existe ningún usuario con rol `ADMIN`. Sin esas claves se registra una advertencia; si la contraseña no cumple la política, el arranque falla.

- El correo se envía en segundo plano desde una cola en memoria (100 mensajes), para que ni la demora ni un fallo del servidor revelen si la cuenta existe. Los fallos se registran y los pendientes se pierden si la API se detiene.
- El enlace es `Auth:PasswordResetUrl` con los parámetros `email` y `token`. Un usuario inactivo no lo recibe.
- Restablecer la contraseña quita el bloqueo por intentos fallidos.
- Cambiar la contraseña cierra todas las sesiones, incluida la actual. Una contraseña actual errónea cuenta para el bloqueo, y una cuenta bloqueada no puede cambiarla.
- Un enlace inválido responde 400 `identity.invalid_reset_token`; una contraseña que no cumple la política, 400 `identity.weak_password`.

- El alta envía al usuario el enlace para definir su contraseña, con la misma validez de 1 hora; si vence, usa la recuperación de contraseña.
- La edición exige la versión leída (`concurrency_stamp` de Identity) y responde 409 `identity.user_modified` si cambió. También cambia con cada inicio de sesión.
- Cambiar el rol o desactivar cierra las sesiones. Cambiar el correo las conserva e invalida los enlaces pendientes.
- RN-01-13 cuenta solo administradores activos con contraseña definida; incumplirla responde 422 `identity.last_admin`. Los cambios de administradores se serializan bloqueando la fila del rol `ADMIN`.
- Activar y desactivar responden 204 y repetirlos no produce cambios.

## Persistencia

- `users`: columnas de Identity más `is_active`, `last_login_at`, `created_at`, `updated_at`. `employee_id` se agrega en la spec 03.
- Índice único sobre `normalized_email`.
- Índice único sobre `user_roles.user_id`, que hace cumplir RN-01-03.
- `password_hash` admite nulo: el usuario nuevo define su contraseña con el enlace de recuperación.
- Tablas de Identity renombradas a `snake_case`; versión del esquema sin passkeys.
- `refresh_tokens`: igual que el SQL de referencia, incluidos índices y restricciones. La clave foránea a `users` se crea en la migración.
- `data_protection_keys`: claves persistidas con `PersistKeysToDbContext`.

## API

| Método y ruta | Descripción | Acceso |
|---|---|---|
| `POST /api/v1/auth/login` | Devuelve access y refresh token | Anónimo |
| `POST /api/v1/auth/refresh` | Rota la sesión | Anónimo (con refresh token) |
| `POST /api/v1/auth/logout` | Revoca la familia del refresh token enviado | Autenticado |
| `POST /api/v1/auth/forgot-password` | Envía el enlace; responde 202 siempre | Anónimo |
| `POST /api/v1/auth/reset-password` | Restablece con el token | Anónimo |
| `POST /api/v1/auth/change-password` | Cambia la propia contraseña | Autenticado |
| `GET /api/v1/auth/me` | Datos de la sesión | Autenticado |
| `GET /api/v1/users`, `GET /api/v1/users/{id}` | Consulta | ADMIN |
| `POST /api/v1/users` | Alta con rol | ADMIN |
| `PUT /api/v1/users/{id}` | Edición y rol | ADMIN |
| `POST /api/v1/users/{id}/activate`, `/deactivate` | Estado | ADMIN |

## Etapas

### Etapa 1: Identity, roles y administrador inicial

- [x] Convención que nombra las claves primarias `<tabla>_pkey`.
- [x] Entidades de Identity, mapeo y migración.
- [x] Persistencia de claves de protección de datos.
- [x] Carga idempotente de roles y administrador desde configuración.
- [x] Política de contraseñas y bloqueo.

**Hecho cuando:** al arrancar sobre una base vacía existen los dos roles y un administrador, y repetir el arranque no duplica datos.

### Etapa 2: inicio de sesión con JWT

- [x] Caso de uso `Login` y emisor JWT.
- [x] Validación JWT Bearer y políticas por rol.
- [x] Implementación de `ICurrentUser` a partir de los claims `sub` y `role`.
- [x] Tipos de `DomainError` para no autenticado (401) y sin permiso (403).
- [x] Esquema Bearer en OpenAPI, para probar desde Scalar.
- [x] `GET /auth/me` y limitación de solicitudes en `/auth`.

**Hecho cuando:** desde Scalar se inicia sesión y se llama a un endpoint protegido; sin token da 401 y con rol insuficiente 403.

### Etapa 3: refresh tokens

- [x] Resultado de operación sin valor, para casos como `Logout`.
- [x] Dominio de rotación y revocación.
- [x] Repositorio y casos `RefreshSession` y `Logout`.
- [x] Detección de reutilización.

**Hecho cuando:** renovar entrega un token nuevo, y usar uno vencido o ya rotado se rechaza y revoca la familia.

### Etapa 4: recuperación y cambio de contraseña

- [x] Adaptador SMTP y plantilla del correo.
- [x] Token codificado en Base64Url dentro del enlace a `Auth:PasswordResetUrl`.
- [x] Casos `ForgotPassword`, `ResetPassword`, `ChangePassword`.

**Hecho cuando:** el correo llega a Mailpit, el enlace funciona una sola vez y las sesiones previas quedan revocadas.

### Etapa 5: administración de usuarios

- [x] Alta, edición, activación y cambio de rol.
- [x] Protección del último administrador.
- [x] Alta sin contraseña en claro: el usuario la define con el enlace de recuperación.

**Hecho cuando:** un ADMIN crea un CASHIER que define su contraseña e inicia sesión.

## Criterios de aceptación

- El recorrido de inicio de sesión y renovación tiene prueba de integración.
- Contraseñas, tokens y clave de firma no aparecen en logs ni respuestas de error.
- La auditoría de las operaciones de este módulo se agrega en la [etapa 2 de la spec 02](02-auditoria.md#etapa-2-eventos-de-identidad).
