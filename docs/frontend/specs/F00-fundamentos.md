# SPEC-F00: Fundamentos del frontend y fixtures

**Depende de:** API del MVP · **Hito:** W1

## Objetivo

Dejar en `web/` la plantilla Sparked adaptada, conectada con la API y con la herramienta de fixtures sobre la que se verifican las demás specs.

## Alcance

Incluye importación y limpieza de la plantilla, idioma, comunicación con la API, componentes comunes y fixtures.
No incluye inicio de sesión (F01) ni despliegue (F09).

## Diseño

| Área | Elementos |
|---|---|
| `core` | `ApiClient`, `Page<T>`, `ApiError`, interceptor de errores, `AppSettings` (moneda y zona; por defecto `ARS` y `America/Argentina/Buenos_Aires` hasta F02) |
| `shared` | Tabla paginada en el servidor, errores de campo, estados de carga, vacío y error, diálogo de confirmación, pipes `money`, `quantity`, `dateTime` y `localDate` |
| `layout` | Layout, barra superior, menú, modo claro/oscuro y configurador de apariencia de la plantilla (SF-12); la elección se recuerda en el navegador |

Los componentes nuevos usan detección de cambios `OnPush` y signals. Los que vienen de la plantilla en `Eager` se convierten al tocarlos.

## Etapas

### Etapa 1: importar la plantilla

- [x] Copiar Sparked (`3bf4cce`) a `web/`, sin su `.git`, conservando `pnpm-lock.yaml` y `LICENSE.md`.
- [x] Renombrar el proyecto a `buena-onda-web` (`package.json`, `angular.json`, carpeta de salida).
- [x] Instalar pnpm 10.28.0 y declarar la versión de Node en `engines`.
- [x] Actualizar `.gitignore` y `.dockerignore` (`web/node_modules`, `web/dist`, `web/.angular`).
- [x] Comprobar con `git status --ignored web` que el `.gitignore` de .NET no excluya código fuente.

**Hecho cuando (FX-00-01):** sin datos. En una copia limpia, `pnpm install --frozen-lockfile` y `pnpm build` terminan bien y `pnpm start` muestra la plantilla en `http://localhost:4200`.

### Etapa 2: limpieza y marca

- [x] Quitar `uikit`, `landing`, `crud`, `documentation`, `empty`, el panel de demostración, sus servicios, `public/demo` y `assets/demo`.
- [x] Conservar el configurador de apariencia, en español, y recordar la elección (SF-12).
- [x] Quitar dependencias sin uso: `primeclt`, `quill`, `chart.js`, Karma, Jasmine y la configuración heredada de ESLint con sus paquetes. Quitar `vercel.json`.
- [x] Configurar Vitest en `angular.json`. La plantilla no trae pruebas y sin ninguna el comando falla: hay una de la apariencia recordada.
- [x] Evitar la excepción `Transition was aborted` del cambio de tema cuando la pestaña carga oculta (`layout.service.ts`).
- [x] Servir la fuente Lato desde el proyecto (`@fontsource/lato`).
- [x] `lang="es"`, locale `es-AR`, textos de Optimus UI en español, título, logotipo de texto y favicon propios.
- [x] Crear la estructura `core`, `shared`, `layout`, `features`.
- [x] Páginas 404, sin permiso y error en español.
- [x] `web/README.md` con los pasos de desarrollo.

**Hecho cuando (FX-00-02):** sin datos. Solo quedan Inicio (vacío) y las páginas de error, en español; una ruta de la demostración muestra la 404; la pestaña de red no registra solicitudes a dominios externos; el modo oscuro y la apariencia elegida en el configurador se conservan al recargar.

### Etapa 3: comunicación y componentes comunes

- [x] `proxy.conf.json`: `/api` y `/health` hacia `http://localhost:5215`.
- [x] `ApiClient`, paginación y recorrido de todas las páginas.
- [x] Interceptor de errores según RU-G-06 a RU-G-09; aviso de 429 con la espera de `Retry-After`; error de red con mensaje propio.
- [x] Componentes y pipes de `shared`.
- [x] El pie de página muestra si la API responde (`/health/live`) y si alcanza la base de datos (`/health/ready`).
- [x] Pruebas: traducción de errores y formato de importes y fechas sin hora.

**Hecho cuando (FX-00-03):** `base`. El pie indica "API disponible" y "Base de datos disponible"; al detener PostgreSQL indica la base "no disponible" con la API disponible, y al detener la API indica ambas sin romper la pantalla; se recupera al levantarlas.

### Etapa 4: fixtures

- [x] `reset-db.sh`, `load.mjs` y `verify.mjs` según [fixtures](../fixtures.md), con sus protecciones.
- [x] Datasets `base`, `identidad`, `maestros`, `volumen`, `inventario`, `jornada`, `ventas` y `reversas`. La API ya los admite todos.
- [x] Verificación `FX-00-04`.
- [x] Documentar el ciclo en `web/README.md`.

**Hecho cuando (FX-00-04):** `reversas`. La carga termina desde una base recién migrada y la verificación confirma: efectivo esperado 24000; stock Pan 67, Carne 4550, Queso 910 y Gaseosa lata 22; V1 y V2 `COMPLETED`; V3 `OPEN` con saldo 5500; una anulación pendiente de 1500 y un reintegro pendiente de 2500. Una segunda carga sin recrear la base se rechaza.

## Criterios de aceptación

- No queda código de demostración ni solicitudes externas.
- Todos los datasets se cargan con un comando.
- No hay secretos versionados.
