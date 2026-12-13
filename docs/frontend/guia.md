# Guía de desarrollo del frontend: Buena Onda Web

Interfaz web del [Buffet MVP](../guia-desarrollo.md): salón y ventas, caja, reversas, administración, inventario, compras y auditoría. Consume la API existente y vive en `web/`, en este mismo repositorio.

## 1. Documentos

| Documento | Contenido |
|---|---|
| [Roadmap](roadmap.md) | Hitos, orden, fixtures y avance |
| [Fixtures](fixtures.md) | Datos reproducibles y cómo se verifica cada etapa |
| [Revisión de cierre](revision-cierre.md) | Recorrido final y límites conocidos |
| [Especificaciones](specs/) | Una por módulo, con sus etapas |

| Spec | Módulo | Depende de |
|---|---|---|
| [F00](specs/F00-fundamentos.md) | Fundamentos y fixtures | API del MVP |
| [F01](specs/F01-identidad-acceso.md) | Identidad y acceso | F00 |
| [F02](specs/F02-administracion.md) | Restaurante y empleados | F01 |
| [F03](specs/F03-catalogo.md) | Catálogo, mesas, descuentos y medios de pago | F02 |
| [F04](specs/F04-caja.md) | Caja | F02 |
| [F05](specs/F05-ventas.md) | Salón y ventas | F03, F04 |
| [F06](specs/F06-reversas.md) | Anulaciones, cortesías y reintegros | F05 |
| [F07](specs/F07-inventario-compras.md) | Inventario, recetas y compras | F03 |
| [F08](specs/F08-auditoria-inicio.md) | Auditoría y panel de inicio | F06 |
| [F09](specs/F09-cierre.md) | Cierre y despliegue | F00 a F08 |
| [F12](specs/F12-combos.md) | Combos | F03, F05, F06, F10 |

## 2. Stack

| Área | Tecnología |
|---|---|
| Plantilla | [Sparked](https://github.com/openng-org/sparked), commit `3bf4cce` (MIT) |
| Framework | Angular 22: componentes standalone, signals, sin zone.js |
| Componentes | Optimus UI 2 (`@openng/optimus-ui`, temas e iconos) |
| Estilos | Tailwind CSS 4 y SCSS del layout de la plantilla |
| Formularios | Reactive Forms |
| Estado | Signals en servicios; sin librería de estado |
| HTTP | `HttpClient` con interceptores |
| Pruebas | Vitest (`ng test`) |
| Paquetes | pnpm 10.28.0 |
| Node | `^22.22.3`, `^24.15.0` o `>=26` |

El README de Sparked menciona Angular 21, pero su `package.json` usa Angular 22. Vale el `package.json`.

## 3. Estructura

```
web/
  fixtures/                 Carga y verificación de datos (Node, sin dependencias)
  proxy.conf.json           /api y /health hacia la API local
  src/app/
    core/                   Cliente de API, sesión, errores, ajustes
    shared/                 Componentes y pipes reutilizables
    layout/                 Layout de la plantilla
    features/<módulo>/      identity, administration, catalog, cash, sales,
                            reversals, inventory, purchasing, audit, home, errors
```

Cada módulo contiene sus rutas (`<módulo>.routes.ts`, carga diferida), su servicio de API, sus modelos y sus pantallas.

Dependencias permitidas: `features` usa `core` y `shared`; `shared` usa `core`; `core` no usa ninguno. Un módulo no importa pantallas de otro; sí puede usar su servicio de API.

## 4. Reglas generales de interfaz

| ID | Regla |
|---|---|
| RU-G-01 | La API es la autoridad: la interfaz no decide permisos ni calcula importes que se guarden |
| RU-G-02 | Totales, saldos, descuentos y esperados se muestran como los devuelve la API |
| RU-G-03 | Los cálculos de ayuda (vuelto, máximo reintegrable, suma de devoluciones) se hacen en centavos enteros y nunca reemplazan la validación de la API |
| RU-G-04 | Mientras una escritura está en curso, su acción queda deshabilitada |
| RU-G-05 | Ningún `POST` se reintenta solo. Si la respuesta se pierde, se vuelve a leer el recurso antes de permitir repetir. Única excepción: el reintento tras renovar la sesión (RU-01-03) |
| RU-G-06 | Las ediciones envían la `version` leída. Ante un 409 `*.modified` se avisa, se recarga el recurso y no se sobrescribe |
| RU-G-07 | Los errores muestran el `detail` en español de la API. Las decisiones del código se toman por `code`, nunca por el texto |
| RU-G-08 | Los errores de validación se muestran junto a su campo (`errors`, en `camelCase`) |
| RU-G-09 | Un 500 muestra un mensaje genérico con el `correlationId` |
| RU-G-10 | Toda pantalla tiene estados de carga, vacío y error con reintento |
| RU-G-11 | Las acciones irreversibles (cobrar, completar, cancelar, cerrar caja, recibir, confirmar) piden confirmación con el importe o el objeto afectado |
| RU-G-12 | Los textos visibles están en español; los identificadores, en inglés |
| RU-G-13 | Fecha y hora se muestran en la zona del restaurante, como `dd/MM/yyyy` y `HH:mm:ss` (es-AR). Las fechas sin hora (`yyyy-MM-dd`) no se convierten con `Date` |
| RU-G-14 | Importes con 2 decimales y la moneda configurada; cantidades vendidas hasta 3; stock, recetas y costos hasta 4 |
| RU-G-15 | Diseño para PC (1280 px o más) y tablet (768 a 1199 px). En teléfono se usa sin desbordes, sin optimizar |
| RU-G-16 | En salón, venta y caja los controles táctiles miden al menos 44 px |
| RU-G-17 | Las pantallas con filtros (ventas, productos, auditoría y reversas) los recuerdan por usuario en este navegador durante 8 horas desde el último cambio, y los recuperan al entrar sin filtros en la dirección. "Restablecer filtros" los deja como al principio y olvida los guardados |

## 5. Consumo de la API

| Tema | Contrato |
|---|---|
| Base | `/api/v1`, URL relativa. En desarrollo la resuelve el proxy; en producción, Caddy |
| Autenticación | `Authorization: Bearer <access token>` |
| Listados | `page`, `pageSize` (máximo 100) y respuesta `{ items, total }` |
| Enumerados | Texto en `UPPER_SNAKE_CASE` |
| Errores | `ProblemDetails` con `code`, `detail`, `correlationId` y, en validación, `errors` |
| Códigos | 400, 401, 403, 404, 409, 422 y 429 (con `Retry-After`), según la [guía de la API](../guia-desarrollo.md#api) |
| Catálogos completos | Los selectores recorren todas las páginas con `pageSize=100` |

Los modelos TypeScript se escriben a mano en cada módulo a partir de los contratos de la API. No se usa generador: `openapi-typescript` exige TypeScript 5 y la plantilla usa 6.

### Cambios de API requeridos

Son pequeños, compatibles y se hacen como etapa explícita de la spec que los usa. Cada uno actualiza la especificación del backend afectada.

| ID | Cambio | Spec | Backend |
|---|---|---|---|
| API-01 | `GET /settings` incluye `timeZone` | F02, etapa 1 | [03](../specs/03-administracion.md) |
| API-02 | Filtro `saleId` en `GET /adjustments` y `GET /refunds`; filtro `status` en `GET /refunds` | F06, etapa 1 | [09](../specs/09-anulaciones-reintegros.md) |

Además, F01 cambia `Auth:PasswordResetUrl` de desarrollo a `http://localhost:4200/auth/reset-password`.

## 6. Navegación por rol

| Sección | Ruta | ADMIN | CASHIER |
|---|---|---|---|
| Inicio | `/` | Sí | Sí |
| Salón | `/floor` | Sí | Sí |
| Ventas | `/sales` | Sí | Sí |
| Caja actual | `/cash` | Sí | Sí |
| Historial de cajas | `/cash/sessions` | Sí | No |
| Anulaciones y reintegros | `/reversals` | Solicita y confirma | Solicita y cancela las propias |
| Catálogo, mesas, descuentos, medios de pago | `/catalog/...` | Sí | No (SF-08) |
| Inventario y recetas | `/inventory/...` | Sí | No |
| Proveedores y compras | `/purchasing/...` | Sí | No |
| Restaurante, empleados, usuarios | `/admin/...` | Sí | No |
| Auditoría | `/audit` | Sí | No |
| Mi contraseña | `/account/password` | Sí | Sí |

Anónimas: `/auth/login`, `/auth/forgot-password`, `/auth/reset-password`.

## 7. Método de trabajo

Rige el [método de trabajo](../guia-desarrollo.md#7-método-de-trabajo) del proyecto (rama por spec, un commit o más por etapa, `git merge --no-ff`, economía de verificación), con estas diferencias.

- Ramas: `spec/fNN-nombre` (`spec/f00-fundamentos-web`).
- Una etapa se marca en el [roadmap](roadmap.md) solo cuando su fixture pasa.

### Definición de terminado

**Etapa**

- [ ] Su [fixture](fixtures.md) pasa: verificación automática, si la tiene, y pasos manuales.
- [ ] `pnpm build` sin advertencias y `pnpm test` en verde.
- [ ] Sin errores en la consola del navegador.
- [ ] Revisada a 1280 px y 768 px de ancho.
- [ ] Si cambió la API: `dotnet build` y `dotnet test` en verde y spec del backend actualizada.

**Spec, antes de integrar en `main`**

- [ ] Todas las etapas terminadas y los criterios de aceptación cumplidos.
- [ ] Permisos probados con ADMIN y CASHIER.
- [ ] Sin secretos en el repositorio, en la consola ni en las URL (salvo el enlace de recuperación).

### Pruebas mínimas

Solo se escriben pruebas unitarias de:

- Renovación de sesión (una sola solicitud en curso).
- Traducción de errores de la API.
- Cálculos de ayuda con dinero (RU-G-03) y formato de fechas sin hora.

No hay pruebas de componentes ni de extremo a extremo automatizadas: los recorridos se verifican con los fixtures.

## 8. Supuestos a validar

| ID | Supuesto | Spec |
|---|---|---|
| SF-01 | Confirmado: el access token vive en memoria; el refresh token, en `localStorage`, para mantener la sesión al recargar y entre pestañas | F01 |
| SF-02 | Confirmado: interfaz solo en español (`es-AR`), sin sistema de traducciones | F00 |
| SF-03 | Confirmado: no hay modo sin conexión | Todas |
| SF-04 | Ticket de venta en F10 (agente local, ESC/POS, sin cambios en la API); comandas, más adelante | En curso |
| SF-05 | Confirmado: el salón se actualiza cada 15 segundos y al volver a la pestaña; sin envío en tiempo real | F05 |
| SF-06 | Confirmado: el vuelto es una calculadora en pantalla; no se guarda | F05 |
| SF-07 | Confirmado: navegadores: versiones actuales de Chrome, Edge, Firefox y Safari (iPad) | Todas |
| SF-08 | Confirmado: CASHIER no ve pantallas de configuración; consulta esos datos dentro de las operaciones | F01, F03 |
| SF-09 | Confirmado: CASHIER cierra la caja sin ver antes el efectivo esperado, que la API reserva a ADMIN; lo ve con la diferencia al cerrar | F04 |
| SF-10 | Confirmado: el panel de inicio muestra solo el estado actual; no hay reportes históricos | F08 |
| SF-11 | Confirmado: producción en el mismo origen que la API, servida por Caddy; CORS sigue cerrado | F09 |
| SF-12 | Confirmado: de la plantilla se conservan el modo claro/oscuro y el configurador de apariencia completo (color principal, superficie, estilo y modo de menú); la elección se recuerda en cada navegador | F00 |
