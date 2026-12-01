# SPEC-F09: Cierre y despliegue

**Depende de:** F00 a F08 · **Hito:** W6 · **Backend:** [despliegue](../../despliegue.md)

## Objetivo

Dejar la aplicación lista para producción, servida junto con la API.

## Reglas

| ID | Regla |
|---|---|
| RU-09-01 | Un solo dominio: Caddy envía `/api/*` y `/health/*` a la API y sirve el resto como archivos estáticos, con `index.html` para las rutas de la aplicación (SF-11) |
| RU-09-02 | `index.html` no se guarda en caché; los archivos con hash, sí, a largo plazo |
| RU-09-03 | Política de seguridad de contenido: todo desde el propio origen; `style-src` admite estilos en línea, que usa Optimus UI; sin scripts en línea (CSS crítico en línea desactivado) |
| RU-09-04 | La imagen del frontend se compila dentro de Docker; no se versionan artefactos |
| RU-09-05 | `PASSWORD_RESET_URL` apunta a `https://DOMINIO/auth/reset-password` |

Los fixtures no se cargan en producción.

## Etapas

### Etapa 1: tablet y accesibilidad

- [x] Revisar todas las pantallas a 768, 1024 y 1280 px.
- [x] Salón, venta y caja: tacto, foco visible, orden de tabulación, etiquetas y contraste en ambos modos.
- [x] Revisar el presupuesto de tamaño inicial de la compilación.

**Hecho cuando (FX-09-01):** `ventas`. A 1024×768 y 768×1024 se cobra y completa V3 sin desplazamiento horizontal ni controles tapados; la venta también se opera con teclado en PC.

Resultado de la etapa:

- Contraste: en modo claro, el color principal usa el tono 700 y se oscurecen peligro, etiquetas y avisos (`layout/service/theme.ts`). La mesa ocupada usa un fondo tenue en los tres estilos.
- Tacto: 44 px en la barra superior, el paginador, los diálogos y los avisos.
- Teclado: el menú fuera de la pantalla no recibe foco; los botones con enlace son una sola parada; al cerrar un diálogo el foco vuelve a quien lo abrió; agregar un producto conserva el foco.
- Optimus UI 2.0.0: se corrige que Enter sobre un número seleccionado lo reemplazara por 0 (`core/library/number-input-enter.ts`).
- Presupuesto inicial: la compilación pesa 476 kB; aviso en 600 kB y error en 1 MB.
- Tablas: celdas más angostas por debajo de 1200 px, para que las acciones queden a la vista.

La revisión se hizo en Chrome de escritorio, con un marco del tamaño exacto de cada ancho. No se probó en un dispositivo táctil ni en Safari (SF-07).

### Etapa 2: despliegue

- [x] Etapa de compilación del frontend e imagen de Caddy con los archivos estáticos.
- [x] `Caddyfile`, `deploy/compose.yaml` y `.env.example`.
- [x] Actualizar `docs/despliegue.md`.

**Hecho cuando (FX-09-02):** sin datos. En el despliegue local de `deploy/` se inicia sesión, recargar una ruta interna funciona, una ruta de API inexistente no devuelve la aplicación, la consola no registra violaciones de la política de contenido y Scalar sigue deshabilitado.

Resultado de la etapa:

- La imagen `buena-onda-web` compila `web/` en Docker y la sirve Caddy (etapa `web` del `Dockerfile`).
- Un archivo que no existe responde 404 en lugar de la aplicación.
- `PASSWORD_RESET_URL` vacía equivale a `https://DOMINIO/auth/reset-password`.
- Caddy no publica `/scalar` ni `/openapi`, aunque se active `OPENAPI_ENABLED`.
- Cada carga de pantalla hace dos solicitudes a `/auth`: con `AUTH_RATE_LIMIT=20`, los equipos de una misma IP admiten unas diez cargas por minuto en total.

FX-09-02 se verificó con Docker en `localhost`, desde una copia limpia, con el certificado local de Caddy y Brave sin ventana. No se probó un dominio público, su certificado ni el envío de correo.

### Etapa 3: recorrido final

- [x] Recorrido completo desde la interfaz, con ambos roles.
- [x] `docs/frontend/revision-cierre.md` con resultados y límites conocidos.
- [x] README y roadmap actualizados.

**Hecho cuando (FX-09-03):** `maestros`. Solo con la interfaz: cargar ingredientes y receta, comprar y recibir, abrir caja, vender, cobrar, anular, reintegrar y cerrar sin diferencia, con el stock esperado.

Resultado de la etapa: FX-09-03 pasa. Los pasos, las comprobaciones y los límites conocidos están en la [revisión de cierre](../revision-cierre.md).

## Criterios de aceptación

- Todos los fixtures del roadmap están marcados.
- El despliegue sigue el procedimiento documentado desde una copia limpia.
