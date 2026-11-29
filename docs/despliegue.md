# Despliegue en producción

Un solo servidor con Docker Compose. Caddy atiende HTTPS con certificado automático; la API y PostgreSQL no publican puertos.

```
Internet ──▶ Caddy (80, 443) ──▶ API (8080) ──▶ PostgreSQL 17
```

Los archivos están en `deploy/`. Todos los comandos se ejecutan en esa carpeta, con `bash` o `sh`.

## Requisitos

- Linux con Docker Engine y el complemento Compose, ejecutado como servicio del sistema. En modo sin privilegios (rootless) o con Podman, la API puede no recibir la IP real de los clientes.
- Un nombre de dominio con registro DNS **A** hacia el servidor. No publicar un registro AAAA: la red de los contenedores es solo IPv4 y todos los clientes IPv6 compartirían una misma IP.
- Puertos 80 y 443 abiertos.
- Una cuenta en un servidor SMTP.
- `git` y `openssl`.
- La subred `172.31.250.0/24` libre. Si está en uso, cambiarla en `compose.yaml`, junto con la IP fija de Caddy y `ReverseProxy__KnownProxies`.

## Primer despliegue

### 1. Código y variables

```sh
git clone https://github.com/jonasmz/FF-CBO.git
cd FF-CBO/deploy
cp .env.example .env
chmod 600 .env
```

Completar `.env`. Las claves se generan así:

```sh
openssl rand -hex 24      # POSTGRES_PASSWORD, POSTGRES_APP_PASSWORD y DATA_PROTECTION_CERT_PASSWORD, una para cada una
openssl rand -base64 48   # JWT_SIGNING_KEY
```

La contraseña del administrador inicial necesita al menos 10 caracteres, con mayúscula, minúscula y número.

### 2. Certificado de protección de datos

Cifra las claves que la API guarda en la base y que firman los enlaces de recuperación de contraseña. Sin él la API no arranca en producción.

```sh
mkdir -m 700 secrets
export CERTPASS="$(grep '^DATA_PROTECTION_CERT_PASSWORD=' .env | cut -d= -f2-)"
openssl req -x509 -newkey rsa:3072 -sha256 -days 3650 -nodes \
    -subj "/CN=buena-onda-data-protection" -keyout secrets/dp.key -out secrets/dp.crt
openssl pkcs12 -export -inkey secrets/dp.key -in secrets/dp.crt \
    -out secrets/data-protection.pfx -passout env:CERTPASS
rm secrets/dp.key secrets/dp.crt
unset CERTPASS
# Lo lee el usuario sin privilegios del contenedor; la carpeta (700) lo protege en el servidor.
chmod 644 secrets/data-protection.pfx
```

Guardar una copia del certificado y de `.env` fuera del servidor. No reemplazar el certificado: las claves ya guardadas dejarían de poder leerse.

### 3. Imágenes, base y arranque

```sh
docker compose --profile tools build
docker compose up -d --wait postgres
docker compose run --rm migrate
docker compose up -d --wait
```

`migrate` aplica el script idempotente generado desde las migraciones y después crea o actualiza el rol de la API (`app-role.sql`): se puede repetir sin efectos. La API no migra al arrancar.

### Usuarios de la base

| Variable | Lo usa | Permisos |
|---|---|---|
| `POSTGRES_USER` | `migrate`, copias y restauración | Superusuario y dueño de las tablas |
| `POSTGRES_APP_USER` | La API | Leer y escribir datos; no cambia el esquema, no accede al historial de migraciones ni administra roles o bases |

### 4. Comprobación

```sh
curl https://DOMINIO/health/ready     # {"status":"Healthy"}
docker compose ps                     # los tres servicios en marcha
```

Iniciar sesión con el administrador, cambiar su contraseña (`POST /api/v1/auth/change-password`), vaciar `SEED_ADMIN_EMAIL` y `SEED_ADMIN_PASSWORD` en `.env` y recrear la API:

```sh
docker compose up -d --wait api
```

Probar la recuperación de contraseña para confirmar que el correo sale. Programar las [copias de seguridad](#copias-de-seguridad).

## Actualizar

1. En `.env`, poner en `APP_VERSION` una etiqueta nueva (por ejemplo, el commit corto) y anotar la anterior.
2. Ejecutar:

```sh
git pull
./backup.sh
docker compose --profile tools build
docker compose stop api
docker compose run --rm migrate
docker compose up -d --wait
```

Hay que construir antes de `migrate`: la imagen de migraciones contiene el script de esa versión.

### Volver a la versión anterior

- Si la actualización no traía migraciones: restaurar el `APP_VERSION` anterior y ejecutar `docker compose up -d --wait`.
- Si las traía: restaurar el `APP_VERSION` anterior y la copia hecha antes de actualizar (`./restore.sh`). Se pierde lo registrado después de la copia. No hay migración hacia atrás.

## Copias de seguridad

```sh
./backup.sh                          # crea backups/buena-onda-<fecha UTC>.dump
./restore.sh backups/ARCHIVO.dump    # restaura
```

Programar la copia diaria, por ejemplo con `crontab -e`:

```
0 4 * * * /ruta/FF-CBO/deploy/backup.sh >> /ruta/backup.log 2>&1
```

- Los scripts no cifran las copias, no las envían a otro equipo ni eliminan las antiguas: copiarlas fuera del servidor y definir cuánto conservarlas.
- `restore.sh` restaura primero en una base aparte; si la copia está dañada, la base en uso no cambia. Si está bien, detiene la API, intercambia las bases y la arranca. La anterior queda como `<base>_before_<fecha>` hasta que se elimine:

```sh
docker compose exec postgres sh -c 'dropdb -U "$POSTGRES_USER" NOMBRE'
```

### Recuperar en un servidor nuevo

Hacen falta la copia, `.env` y `secrets/data-protection.pfx`.

```sh
git clone https://github.com/jonasmz/FF-CBO.git
cd FF-CBO/deploy
# Colocar .env y secrets/ guardados.
docker compose --profile tools build
docker compose up -d --wait postgres
./restore.sh /ruta/ARCHIVO.dump
docker compose up -d --wait
```

Conviene usar la versión con la que se hizo la copia. Con una más nueva, la API no arranca hasta aplicar las migraciones: si `restore.sh` falla al arrancarla, ejecutar `docker compose run --rm migrate` y `docker compose up -d --wait`.

## Operación

| Tarea | Comando o cambio |
|---|---|
| Ver registros | `docker compose logs -f api` (JSON, con identificador de correlación) |
| Parches de PostgreSQL y Caddy | `docker compose pull postgres caddy` y `docker compose up -d --wait` |
| Parches de la imagen de .NET | `docker compose --profile tools build --pull` y `docker compose up -d --wait` |
| Cambiar la clave de firma | Editar `JWT_SIGNING_KEY` y `docker compose up -d api`; los access tokens vigentes dejan de servir |
| Cambiar la clave de la API en la base | Editar `POSTGRES_APP_PASSWORD`, `docker compose up -d --wait postgres`, `docker compose run --rm migrate` y `docker compose up -d --wait` |
| Cambiar la clave del dueño de la base | `ALTER ROLE` en PostgreSQL, luego `.env` y `docker compose up -d --wait` |
| Documentación interactiva | `OPENAPI_ENABLED=true` solo mientras se necesite: es pública |
| Muchos equipos tras una misma IP | Subir `AUTH_RATE_LIMIT` si aparecen respuestas 429 |

No ejecutar `docker compose down -v`: elimina la base y los certificados.

## Configuración propia de producción

`compose.yaml` traduce `.env` a la configuración de la API. En otra plataforma, definir estas variables además de las de la [guía de desarrollo](guia-desarrollo.md#8-configuración):

| Variable | Valor |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__Default` | Con un rol que solo maneje datos, creado con `deploy/app-role.sql` después de cada migración |
| `ReverseProxy__KnownProxies` | IP del proxy que atiende HTTPS; solo de él se aceptan `X-Forwarded-For` y `X-Forwarded-Proto` |
| `DataProtection__CertificatePath`, `DataProtection__CertificatePassword` | Certificado PKCS#12 con clave privada |
| `AllowedHosts` | Dominio público y los nombres que usen las comprobaciones de salud |
| `Cors__AllowedOrigins` | Orígenes del cliente web, separados por comas |

El proxy debe terminar TLS, redirigir HTTP, enviar HSTS y reemplazar las cabeceras `X-Forwarded-*` que mande el cliente.
