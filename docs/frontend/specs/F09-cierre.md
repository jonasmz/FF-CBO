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

- [ ] Revisar todas las pantallas a 768, 1024 y 1280 px.
- [ ] Salón, venta y caja: tacto, foco visible, orden de tabulación, etiquetas y contraste en ambos modos.
- [ ] Revisar el presupuesto de tamaño inicial de la compilación.

**Hecho cuando (FX-09-01):** `ventas`. A 1024×768 y 768×1024 se cobra y completa V3 sin desplazamiento horizontal ni controles tapados; la venta también se opera con teclado en PC.

### Etapa 2: despliegue

- [ ] Etapa de compilación del frontend e imagen de Caddy con los archivos estáticos.
- [ ] `Caddyfile`, `deploy/compose.yaml` y `.env.example`.
- [ ] Actualizar `docs/despliegue.md`.

**Hecho cuando (FX-09-02):** sin datos. En el despliegue local de `deploy/` se inicia sesión, recargar una ruta interna funciona, una ruta de API inexistente no devuelve la aplicación, la consola no registra violaciones de la política de contenido y Scalar sigue deshabilitado.

### Etapa 3: recorrido final

- [ ] Recorrido completo desde la interfaz, con ambos roles.
- [ ] `docs/frontend/revision-cierre.md` con resultados y límites conocidos.
- [ ] README y roadmap actualizados.

**Hecho cuando (FX-09-03):** `maestros`. Solo con la interfaz: cargar ingredientes y receta, comprar y recibir, abrir caja, vender, cobrar, anular, reintegrar y cerrar sin diferencia, con el stock esperado.

## Criterios de aceptación

- Todos los fixtures del roadmap están marcados.
- El despliegue sigue el procedimiento documentado desde una copia limpia.
