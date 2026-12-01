# Buena Onda

API REST y aplicación web para la operación de un único restaurante: ventas, caja, inventario con recetas, compras, usuarios y auditoría. .NET 10 con arquitectura hexagonal y PostgreSQL 17.

El diseño está en la [guía de desarrollo](docs/guia-desarrollo.md) y el avance en el [roadmap](docs/roadmap.md). La interfaz web (Angular) está en [`web/`](web/README.md); su diseño y avance, en [docs/frontend](docs/frontend/guia.md), y los límites conocidos, en su [revisión de cierre](docs/frontend/revision-cierre.md).

## Requisitos previos

- SDK de .NET 10.
- Docker o Podman, con Compose.
- Puertos libres en la máquina local: 5432, 1025, 8025 (se cambian en `.env`) y 5215 (API).

Todos los comandos se ejecutan desde la raíz del repositorio. Con Podman, reemplazar `docker compose` por `podman compose`.

## Levantar el proyecto

### 1. Variables del entorno local

```sh
cp .env.example .env
```

Completar `POSTGRES_PASSWORD` en `.env` con una clave solo para uso local, sin espacios, `;`, `$` ni comillas. El archivo no se versiona.

### 2. PostgreSQL 17 y Mailpit

```sh
docker compose up -d --wait
```

La interfaz de Mailpit queda en <http://localhost:8025>.

### 3. Cadena de conexión

Se guarda en `dotnet user-secrets`, fuera del repositorio. Usar la clave definida en `.env` y, si se cambiaron, también el puerto, la base y el usuario:

```sh
dotnet user-secrets set "ConnectionStrings:Default" "Host=127.0.0.1;Port=5432;Database=buena_onda;Username=buena_onda;Password=CLAVE" --project src/BuenaOnda.Api
```

Sin cadena de conexión la API no arranca.

### 4. Migraciones

La API no migra al arrancar. `dotnet-ef` se instala desde el manifiesto local y necesita los paquetes ya restaurados:

```sh
dotnet tool restore
dotnet restore
dotnet ef database update --project src/BuenaOnda.Infrastructure --startup-project src/BuenaOnda.Api
```

En una base nueva, el registro puede mostrar un error al consultar `__EFMigrationsHistory`: la tabla todavía no existe y se crea a continuación.

### 5. Clave de firma y administrador inicial

La API firma los tokens con una clave de al menos 32 bytes y no arranca sin ella:

```sh
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)" --project src/BuenaOnda.Api
```

Al arrancar, la API crea los roles y, si no hay ningún administrador, el usuario definido en estas claves:

```sh
dotnet user-secrets set "Seed:AdminEmail" "CORREO" --project src/BuenaOnda.Api
dotnet user-secrets set "Seed:AdminPassword" "CLAVE" --project src/BuenaOnda.Api
```

La contraseña necesita al menos 10 caracteres, con mayúscula, minúscula y número.

### 6. Correo

En desarrollo no hace falta configurar nada: `appsettings.Development.json` apunta a Mailpit en el puerto 1025 y arma los enlaces con `http://localhost:4200/auth/reset-password`, la pantalla del [cliente web](web/README.md). Si cambió `MAILPIT_SMTP_PORT`:

```sh
dotnet user-secrets set "Email:Port" "PUERTO" --project src/BuenaOnda.Api
```

En otros entornos son obligatorias `Email:Host`, `Email:Port`, `Email:From` y `Auth:PasswordResetUrl`. Las claves están en la [guía de desarrollo](docs/guia-desarrollo.md#8-configuración).

### 7. API

La API no arranca si la base no está disponible o le faltan migraciones.

```sh
dotnet run --project src/BuenaOnda.Api
```

| Dirección | Respuesta esperada |
|---|---|
| <http://localhost:5215/scalar> | Documentación interactiva |
| <http://localhost:5215/health/live> | 200: el proceso responde |
| <http://localhost:5215/health/ready> | 200 si la base está disponible; 503 si no |

Para probar desde Scalar: ejecutar `POST /api/v1/auth/login` con el administrador, copiar `accessToken` en la autenticación Bearer y llamar a `GET /api/v1/auth/me`. `POST /api/v1/auth/refresh` cambia el `refreshToken` por credenciales nuevas; cada uno sirve una sola vez.

Para probar la recuperación: ejecutar `POST /api/v1/auth/forgot-password`, abrir el correo en Mailpit (<http://localhost:8025>) y seguir el enlace con el cliente web en marcha, o enviar su `email` y `token` a `POST /api/v1/auth/reset-password`.

Para dar de alta un usuario: con la sesión del administrador, ejecutar `POST /api/v1/users` con `email` y `role` (`ADMIN` o `CASHIER`). El usuario recibe en Mailpit el enlace para definir su contraseña, que se define como en la recuperación.

`/scalar` y el documento OpenAPI (`/openapi/v1.json`) se publican en desarrollo. En otros entornos requieren `OpenApi:Enabled=true`.

### 8. Aplicación web

Con la API en marcha, en `web/` (requisitos en su [README](web/README.md)):

```sh
pnpm install --frozen-lockfile
pnpm start
```

Queda en <http://localhost:4200>.

## Probar

```sh
dotnet build
dotnet test
```

Las pruebas de integración crean su propio PostgreSQL 17 con Testcontainers: necesitan el motor de contenedores en marcha, pero no los pasos anteriores. Con Podman, activar su socket (`systemctl --user enable --now podman.socket`) y definir `DOCKER_HOST` con la ruta que informa `podman info --format '{{.Host.RemoteSocket.Path}}'`, con el prefijo `unix://`.

### Verificación de los requisitos base

| Requisito | Cómo se comprueba |
|---|---|
| Compila sin advertencias (RF-00-01) | `dotnet build`; las advertencias se tratan como errores |
| El dominio no tiene dependencias externas (RF-00-02) | `dotnet test` |
| Un solo comando levanta PostgreSQL 17 y el correo de desarrollo (RF-00-03) | Paso 2 |
| Errores como `ProblemDetails` sin detalles internos (RF-00-04) | Con la API en marcha, `curl -i http://localhost:5215/no-existe` devuelve 401 con `code: common.unauthorized`. Las excepciones se tratan en `GlobalExceptionHandler` |
| Documentación interactiva en `/scalar` (RF-00-05) | Paso 7 |

## Migraciones

Agregar una migración:

```sh
dotnet ef migrations add Nombre --project src/BuenaOnda.Infrastructure --startup-project src/BuenaOnda.Api --output-dir Persistence/Migrations
```

Comprobar que el modelo no tenga cambios sin migración (debe terminar sin errores antes de cada commit que toque el modelo):

```sh
dotnet ef migrations has-pending-model-changes --project src/BuenaOnda.Infrastructure --startup-project src/BuenaOnda.Api
```

En producción se aplica un script, no `database update`:

```sh
dotnet ef migrations script --idempotent --project src/BuenaOnda.Infrastructure --startup-project src/BuenaOnda.Api --output migrate.sql
```

## Producción

El compose de producción (API, base y aplicación web) y las copias de seguridad están en `deploy/`; el procedimiento, en [despliegue](docs/despliegue.md).

## Detener el entorno

```sh
docker compose down
```

Los datos se conservan en un volumen. `docker compose down -v` lo elimina junto con la base.
