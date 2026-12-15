# Despliegue en producción

Un solo servidor con Docker Compose y un solo dominio, directo a Internet o detrás de [Cloudflare](#cloudflare). Caddy atiende HTTPS con certificado automático, sirve la aplicación web y envía `/api` y `/health` a la API; la API y PostgreSQL no publican puertos.

```
Internet ──▶ Caddy (80, 443) ──┬─ /api, /health ──▶ API (8080) ──▶ PostgreSQL 17
                               └─ resto ──────────▶ aplicación web (archivos estáticos)
```

Los archivos están en `deploy/`. Todos los comandos se ejecutan en esa carpeta, con `bash` o `sh`.

## Entornos

| | Testing | Producción |
|---|---|---|
| Máquina | VM de LXD local `testing-services` (proyecto `default`) | VM en DonWeb |
| Dominio | `complejobuenaonda.com` | Gestionado en [Cloudflare](#cloudflare) |
| Carpeta | `/opt/buena-onda-app` | `/opt/cbo-app` |
| Rama | `staging` | `main` |
| Origen del código | Bundle de git (`/root/bo.bundle`) | `git pull` desde GitHub |

La VM de testing no se actualiza con `git pull` desde GitHub: se le envía un bundle desde el equipo de desarrollo y se entra con `lxc exec`.

```sh
# En el equipo de desarrollo, desde la raíz del repositorio
git bundle create /tmp/bo.bundle staging
lxc file push /tmp/bo.bundle testing-services/root/bo.bundle --project default
lxc exec testing-services --project default -- bash

# Dentro de la VM
cd /opt/buena-onda-app && git pull --ff-only /root/bo.bundle staging
cd deploy
```

Después, seguir [Actualizar](#actualizar) a partir de `.env`, sin el `git pull`.

## Requisitos

- Linux con Docker Engine y el complemento Compose, ejecutado como servicio del sistema. En modo sin privilegios (rootless) o con Podman, la API puede no recibir la IP real de los clientes.
- Un nombre de dominio con registro DNS **A** hacia el servidor. Sin Cloudflare, no publicar un registro AAAA: la red de los contenedores es solo IPv4 y todos los clientes IPv6 compartirían una misma IP. Con Cloudflare no aplica: la IP del visitante llega en `CF-Connecting-IP`.
- Puertos 80 y 443 abiertos.
- Una cuenta en un servidor SMTP.
- `git` y `openssl`.
- La subred `172.31.250.0/24` libre. Si está en uso, cambiarla en `compose.yaml`, junto con la IP fija de Caddy y `ReverseProxy__KnownProxies`.

## Primer despliegue

### 1. Código y variables

La aplicación se instala en `/opt/cbo-app`; todos los comandos de esta guía se ejecutan desde `/opt/cbo-app/deploy`.

```sh
sudo mkdir -p /opt/cbo-app && sudo chown "$USER": /opt/cbo-app
git clone https://github.com/jonasmz/FF-CBO.git /opt/cbo-app
cd /opt/cbo-app/deploy
cp .env.example .env
chmod 600 .env
```

Completar `.env`. `PASSWORD_RESET_URL` puede quedar vacía: se usa `https://DOMINIO/auth/reset-password`. Las claves se generan así:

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

La primera orden compila también la aplicación web dentro de Docker: el servidor no necesita Node ni artefactos previos.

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

Abrir `https://DOMINIO`, iniciar sesión con el administrador, cambiar su contraseña (menú "Mi cuenta", "Mi contraseña"), vaciar `SEED_ADMIN_EMAIL` y `SEED_ADMIN_PASSWORD` en `.env` y recrear la API:

```sh
docker compose up -d --wait api
```

Probar "recuperar contraseña" desde el inicio de sesión para confirmar que el correo sale y que el enlace abre la aplicación. Programar las [copias de seguridad](#copias-de-seguridad).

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
0 4 * * * /opt/cbo-app/deploy/backup.sh >> /opt/cbo-app/deploy/backups/backup.log 2>&1
```

- `backup.sh` no cifra las copias, no las envía a otro equipo ni elimina las antiguas. Para eso está `backup-offsite.sh` (ver [Copias fuera del servidor](#copias-fuera-del-servidor)), que la reemplaza en la tarea diaria.
- `restore.sh` restaura primero en una base aparte; si la copia está dañada, la base en uso no cambia. Si está bien, detiene la API, intercambia las bases y la arranca. La anterior queda como `<base>_before_<fecha>` hasta que se elimine:

```sh
docker compose exec postgres sh -c 'dropdb -U "$POSTGRES_USER" NOMBRE'
```

### Copias fuera del servidor

`backup-offsite.sh` arma una copia integral (base, `.env`, `secrets/` y versión), la cifra con [age](https://age-encryption.org), la sube a MEGA con [MEGAcmd](https://mega.io/cmd), comprueba lo subido y rota:

| Grupo en MEGA | Cuándo | Se conservan |
|---|---|---|
| `diarias` | Cada ejecución | 30 |
| `semanales` | Domingos | 12 |
| `mensuales` | Día 1 | 12 |
| `imagenes` | Al cambiar `APP_VERSION` | 2 |

Las imágenes ocupan varios cientos de MB por versión. Con `UPLOAD_IMAGES=false` en `backup.conf` no se suben (las ya subidas se conservan); al recuperar habrá que compilar.

En el servidor quedan las 7 últimas bases en `backups/nightly/`. La rotación es por cantidad y solo borra después de subir con éxito. Si algo falla, envía un correo con los datos SMTP de `.env`.

Preparación, una sola vez:

1. Instalar `age` (`sudo apt install age`) y MEGAcmd desde [mega.io/cmd](https://mega.io/cmd).
2. En **otro equipo**, `age-keygen -o buena-onda-backup.key`. Guardar el archivo fuera del servidor y de MEGA: sin él las copias no se pueden abrir.
3. `cp backup.conf.example backup.conf && chmod 600 backup.conf` y completar la clave pública (`age1...`) y el correo de aviso.
4. Con el usuario que ejecutará la tarea: `mega-cmd` y, dentro, `login CORREO --auth-code=CODIGO` (pide la clave aparte). La sesión queda guardada.
5. `./backup-offsite.sh --test-alert` y luego `./backup-offsite.sh`.
6. Programarla con `crontab -e`:

   ```
   0 0 * * * /opt/cbo-app/deploy/backup-offsite.sh >> /opt/cbo-app/deploy/backups/offsite.log 2>&1
   ```

El aviso no cubre que la tarea no llegue a ejecutarse (servidor apagado, `cron` detenido): revisar de vez en cuando las fechas en MEGA.

#### Restaurar desde MEGA

Descargar la copia y abrirla en el equipo que tiene la clave privada:

```sh
mkdir copia && age -d -i buena-onda-backup.key buena-onda-FECHA.tar.age | tar -x -C copia
(cd copia && sha256sum -c SHA256SUMS)
```

Contiene `base.dump`, `env` (es el `.env`), `secrets/` y `version.txt` (commit y versión). Seguir [Recuperar en un servidor nuevo](#recuperar-en-un-servidor-nuevo). Con las imágenes guardadas no hace falta compilar:

```sh
age -d -i buena-onda-backup.key imagenes-FECHA-VERSION.tar.gz.age | gunzip | docker load
```

Probar una restauración cada mes.

### Recuperar en un servidor nuevo

Hacen falta la copia, `.env` y `secrets/data-protection.pfx`.

```sh
sudo mkdir -p /opt/cbo-app && sudo chown "$USER": /opt/cbo-app
git clone https://github.com/jonasmz/FF-CBO.git /opt/cbo-app
cd /opt/cbo-app/deploy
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
| Parches de PostgreSQL | `docker compose pull postgres` y `docker compose up -d --wait` |
| Parches de Caddy, .NET y Node | `docker compose --profile tools build --pull` y `docker compose up -d --wait` |
| Cambiar el `Caddyfile` o `ORIGIN_MODE` | `docker compose up -d --wait --force-recreate caddy` |
| Cambiar la clave de firma | Editar `JWT_SIGNING_KEY` y `docker compose up -d api`; los access tokens vigentes dejan de servir |
| Cambiar la clave de la API en la base | Editar `POSTGRES_APP_PASSWORD`, `docker compose up -d --wait postgres`, `docker compose run --rm migrate` y `docker compose up -d --wait` |
| Cambiar la clave del dueño de la base | `ALTER ROLE` en PostgreSQL, luego `.env` y `docker compose up -d --wait` |
| Documentación interactiva | No se publica: Caddy no envía `/scalar` ni `/openapi` a la API. Consultarla en un entorno de desarrollo |
| Muchos equipos tras una misma IP | Subir `AUTH_RATE_LIMIT` si aparecen respuestas 429 |

No ejecutar `docker compose down -v`: elimina la base y los certificados.

## Cloudflare

Con el dominio en Cloudflare (registro **A** con proxy activado), SSL/TLS en **Full (strict)**, Caddy usa `ORIGIN_MODE=cloudflare`:

```
Visitante ──▶ Cloudflare ──mTLS──▶ Caddy (443) ──▶ API
```

- **Certificado de origen**: Origin CA de Cloudflare, sin renovaciones (hasta 15 años). Solo lo confía Cloudflare: no sirve para entrar sin el proxy.
- **Authenticated Origin Pulls a nivel de zona**: Cloudflare presenta un certificado de cliente propio y Caddy corta el handshake de quien no lo tenga. Solo Cloudflare llega a la aplicación, así que `CF-Connecting-IP` es confiable y no hay que mantener rangos de IP. Caddy también rechaza un SNI distinto del dominio.
- **IP del cliente**: Caddy pasa `CF-Connecting-IP` como `X-Forwarded-For`; la API sigue confiando solo en la IP fija de Caddy. El límite de `/auth` y la auditoría usan la IP del visitante.

### Configuración

1. **Certificado de origen**: en Cloudflare, **SSL/TLS → Origin Server → Origin Certificates → Create Certificate** (dominio y, si se quiere, `*.DOMINIO`). Crear la carpeta con `mkdir -p -m 700 secrets/cloudflare` (en `deploy/`) y guardar el certificado como `secrets/cloudflare/origin.pem` y la clave como `origin.key` (solo se muestra una vez), con `chmod 600 origin.key`.
2. **Certificado de cliente propio**, en el servidor:

   ```sh
   cd /opt/cbo-app/deploy
   ./cloudflare-certs.sh
   ```

   Crea `secrets/cloudflare/client-ca.pem` (la usa Caddy), `client.pem` y `client.key`, con vigencia de 10 años: al vencer hay que repetirlo y volver a subirlo. Guardar una copia fuera del servidor.
3. **Subirlo a Cloudflare**: **SSL/TLS → Origin Server → Authenticated Origin Pulls → Zone-level**, subir `client.pem` y `client.key`. Después borrarlos del servidor (`rm secrets/cloudflare/client.*`): Caddy solo necesita `client-ca.pem`. No usar el interruptor *Global* (certificado compartido por todos los clientes de Cloudflare).
4. **Caddy**: en `.env`, `ORIGIN_MODE=cloudflare`, y `docker compose up -d --wait --force-recreate caddy`.
5. **Activar Zone-level** en Cloudflare, solo con Caddy ya en este modo: antes de eso, Cloudflare no presenta el certificado y el sitio responde 525/526.
6. **Panel de Cloudflare**: desactivar *Rocket Loader* y *Auto Minify* (pueden romper la aplicación). `index.html` ya se sirve con `no-store`.
7. **Firewall**: permitir 22, 80 y 443; no hace falta limitar 443 a rangos de Cloudflare.

### Comprobación

```sh
curl -sk --max-time 5 -o /dev/null -w "%{http_code}\n" --resolve DOMINIO:443:IP_SERVIDOR https://DOMINIO/health/ready   # sin respuesta (000): mTLS rechaza lo que no viene de Cloudflare
curl https://DOMINIO/health/ready                                                                                        # {"status":"Healthy"} por Cloudflare
```

No combinar `ORIGIN_MODE=cloudflare` con `CADDY_TLS`: ambos definen el certificado.

## Servidor de pruebas en una red local

Para probar con PC de la red local, sin DNS público ni servidor de correo. Es el mismo despliegue, con dos opciones en `.env`:

```sh
CADDY_TLS="tls internal"      # certificado emitido por la CA propia de Caddy
COMPOSE_PROFILES=mail-test    # Mailpit recibe los correos, sin enviarlos
EMAIL_HOST=mailpit
EMAIL_PORT=1025
EMAIL_SECURITY=None
```

Los correos se ven en `http://SERVIDOR:8025`.

Para entrar también por IP, sin tocar el archivo `hosts` (por ejemplo, desde un teléfono), agregar `LAN_HOST=IP_ANFITRION`. Caddy emite un certificado para esa IP con la misma CA y la API acepta ese nombre. El agente de impresión solo acepta el origen `https://DOMINIO`: la impresión necesita entrar por el nombre.

### Servidor en una VM de LXD

La VM queda detrás del NAT de `lxdbr0`. Se fija su IP y se reenvían los puertos desde la IP del anfitrión en la red local (en modo NAT, LXD no acepta `0.0.0.0`):

```sh
lxc config device override VM eth0 ipv4.address=IP_VM
for port in 80 443 8025; do
    lxc config device add VM bo-$port proxy listen=tcp:IP_ANFITRION:$port connect=tcp:IP_VM:$port nat=true
done
```

Conviene reservar la IP del anfitrión en el router: si cambia, hay que volver a crear los reenvíos. Si el anfitrión usa firewalld, debe permitir el tráfico reenviado de su zona hacia `lxdbr0` en esos puertos.

Si el anfitrión también tiene Docker, Docker pone la política de `FORWARD` en `DROP` y descarta el tráfico reenviado a la VM: los puertos responden desde el anfitrión pero no desde otro equipo. Se evita con `{ "ip-forward-no-drop": true }` en `/etc/docker/daemon.json` y `sudo systemctl restart docker`.

### Cada PC de prueba

1. **Nombre**: agregar `IP_ANFITRION DOMINIO` al archivo `hosts` (`/etc/hosts` en Linux, `C:\Windows\System32\drivers\etc\hosts` en Windows, como administrador).
2. **Certificado**: confiar en la CA de Caddy. El sitio envía HSTS, así que el navegador no deja continuar con un certificado no confiable. Se obtiene con:

   ```sh
   docker compose exec -T caddy cat /data/caddy/pki/authorities/local/root.crt > buena-onda-ca.crt
   ```

   | Sistema | Instalación |
   |---|---|
   | Fedora | `sudo cp buena-onda-ca.crt /etc/pki/ca-trust/source/anchors/ && sudo update-ca-trust` |
   | Linux Mint, Ubuntu, Debian | `sudo cp buena-onda-ca.crt /usr/local/share/ca-certificates/ && sudo update-ca-certificates` |
   | Windows | Doble clic en el archivo → **Instalar certificado** → **Equipo local** → **Entidades de certificación raíz de confianza** |

   Chrome usa el almacén del sistema en Windows. En Linux usa su propio almacén (NSS): importar la CA en `chrome://certificate-manager` → **Certificados locales** → **Personalizados** → **Importar**, marcando la confianza para sitios web. Firefox necesita lo mismo en su configuración.

La CA se crea con el volumen `caddy_data`: si se borra, hay que repartir la nueva.

## Aplicación web

La imagen `buena-onda-web` es Caddy con la compilación de `web/` en `/srv`; las rutas están en `deploy/Caddyfile`.

| Solicitud | Respuesta |
|---|---|
| `/api/*`, `/health/*` | La API; una ruta inexistente devuelve su error (404, o 401 sin sesión) |
| `/media/*` y archivos con hash | El archivo, guardado en caché por un año |
| Un archivo que no existe | 404 |
| Cualquier otra ruta | `index.html`, sin caché |

Todas las respuestas llevan una política de contenido que solo admite recursos del propio origen y estilos en línea, sin scripts en línea. Tras actualizar, una pestaña abierta puede necesitar recargarse.

## Configuración propia de producción

`compose.yaml` traduce `.env` a la configuración de la API. En otra plataforma, definir estas variables además de las de la [guía de desarrollo](guia-desarrollo.md#8-configuración):

| Variable | Valor |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__Default` | Con un rol que solo maneje datos, creado con `deploy/app-role.sql` después de cada migración |
| `ReverseProxy__KnownProxies` | IP del proxy que atiende HTTPS; solo de él se aceptan `X-Forwarded-For` y `X-Forwarded-Proto` |
| `DataProtection__CertificatePath`, `DataProtection__CertificatePassword` | Certificado PKCS#12 con clave privada |
| `AllowedHosts` | Dominio público y los nombres que usen las comprobaciones de salud |
| `Auth__PasswordResetUrl` | `https://DOMINIO/auth/reset-password` |
| `Cors__AllowedOrigins` | Vacío si la aplicación web se sirve desde el mismo origen |

El proxy debe terminar TLS, redirigir HTTP, enviar HSTS, reemplazar las cabeceras `X-Forwarded-*` que mande el cliente y servir la aplicación web como indica la tabla anterior.
