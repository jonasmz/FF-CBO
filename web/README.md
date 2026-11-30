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

`pnpm start` envía `/api` y `/health` a la API en <http://localhost:5215> (`proxy.conf.json`). La API y su base se arrancan según el [README principal](../README.md).

## Estructura

| Carpeta | Contenido |
|---|---|
| `src/app/core` | Cliente de API, sesión, errores y ajustes |
| `src/app/shared` | Componentes y pipes reutilizables |
| `src/app/layout` | Layout, barra superior, menú, modo claro/oscuro y configurador de apariencia |
| `src/app/features` | Un módulo por carpeta |

`features` usa `core` y `shared`; `shared` usa `core`; `core` no usa ninguno.
