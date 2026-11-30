# Buena Onda Web

Interfaz web del Buffet MVP, basada en la plantilla [Sparked](https://github.com/openng-org/sparked) (MIT, ver `LICENSE.md`). La planificación está en [`docs/frontend/`](../docs/frontend/guia.md).

## Requisitos

- Node `^22.22.3`, `^24.15.0` o `>=26`.
- pnpm 10.28.0.

## Desarrollo

Todos los comandos se ejecutan en `web/`.

| Comando | Uso |
|---|---|
| `pnpm install --frozen-lockfile` | Instala las dependencias |
| `pnpm start` | Servidor de desarrollo en <http://localhost:4200> |
| `pnpm build` | Compilación de producción en `dist/buena-onda-web` |
| `pnpm test` | Pruebas unitarias con Vitest |
| `pnpm format` | Formatea el código con Prettier |
| `pnpm fixtures:load <dataset>` | Carga datos de prueba en la API |
| `pnpm fixtures:verify <FX-id>` | Comprueba el resultado de un fixture |

`pnpm start` envía `/api` y `/health` a la API en <http://localhost:5215> (`proxy.conf.json`). La API y su base se arrancan según el [README principal](../README.md).

## Fixtures

Datos reproducibles para verificar cada etapa, descritos en [fixtures](../docs/frontend/fixtures.md). Usan una base propia, que se elimina en cada ciclo, y solo servicios locales. Requieren PostgreSQL y Mailpit en marcha y la API configurada según el [README principal](../README.md).

Una vez, en `web/`: copiar `fixtures/.env.example` como `fixtures/.env` y completarlo. El archivo no se versiona. Si el puerto, la clave o el usuario de PostgreSQL cambiaron en el `.env` de la raíz, reflejarlo en `FIXTURES_CONNECTION_STRING`.

En cada ciclo:

1. Detener la API y recrear la base, en `web/`:

   ```sh
   ./fixtures/reset-db.sh
   ```

2. Arrancar la API contra esa base, desde la raíz del repositorio y con la misma cadena de `FIXTURES_CONNECTION_STRING`:

   ```sh
   ConnectionStrings__Default="CADENA" dotnet run --project src/BuenaOnda.Api
   ```

   En una base nueva crea el administrador de `Seed:AdminEmail` y `Seed:AdminPassword`, que deben coincidir con `FIXTURES_ADMIN_EMAIL` y `FIXTURES_ADMIN_PASSWORD`.

3. Cargar un dataset y verificar, en `web/`:

   ```sh
   pnpm fixtures:load reversas
   pnpm fixtures:verify FX-00-04
   ```

Datasets: `base`, `identidad`, `maestros`, `volumen`, `inventario`, `jornada`, `ventas` y `reversas`. Cada uno carga también los anteriores. La carga se rechaza si la base ya tiene datos; si se interrumpe, hay que recrearla.

## Estructura

| Carpeta | Contenido |
|---|---|
| `src/app/core` | Cliente de API, sesión, errores y ajustes |
| `src/app/shared` | Componentes y pipes reutilizables |
| `src/app/layout` | Layout, barra superior, menú, modo claro/oscuro y configurador de apariencia |
| `src/app/features` | Un módulo por carpeta |

`features` usa `core` y `shared`; `shared` usa `core`; `core` no usa ninguno.
