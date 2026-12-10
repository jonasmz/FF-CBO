# Guía de desarrollo: Buffet MVP (Buena Onda)

API REST para la operación de un único restaurante: ventas de mesa y directas, caja, inventario con recetas, compras, usuarios y auditoría.

## 1. Documentos del proyecto

| Documento | Contenido |
|---|---|
| [Roadmap](roadmap.md) | Hitos, orden y avance |
| [Especificaciones](specs/) | Una por módulo, con sus etapas de desarrollo |
| [Resumen del esquema](../reqs/resumen_esquema.md) | Tablas y reglas de datos |
| [Esquema SQL v1.1](../reqs/buffet_mvp_postgres.sql) | Referencia del modelo de datos |
| [Despliegue](despliegue.md) | Producción, actualización y copias de seguridad |
| [Revisión de cierre](revision-cierre.md) | Verificaciones del MVP y límites conocidos |
| [Frontend](frontend/guia.md) | Guía, roadmap, fixtures y especificaciones de la interfaz web |

### Módulos

| Spec | Módulo | Depende de |
|---|---|---|
| [00](specs/00-fundamentos.md) | Fundamentos de la solución | — |
| [01](specs/01-identidad-acceso.md) | Identidad y acceso | 00 |
| [02](specs/02-auditoria.md) | Auditoría | 01 |
| [03](specs/03-administracion.md) | Restaurante y empleados | 02 |
| [04](specs/04-catalogo-mesas.md) | Catálogo y mesas | 02 |
| [05](specs/05-inventario-recetas.md) | Inventario y recetas | 03, 04 |
| [06](specs/06-compras.md) | Proveedores y compras | 05 |
| [07](specs/07-caja.md) | Caja y medios de pago | 02 |
| [08](specs/08-ventas.md) | Ventas, descuentos y cobros | 03, 04, 05, 07 |
| [09](specs/09-anulaciones-reintegros.md) | Anulaciones, cortesías y reintegros | 08 |
| [11](specs/11-reportes.md) | Reportes operativos y exportación | 08, 09 |

## 2. Stack tecnológico

| Área | Tecnología |
|---|---|
| Plataforma | .NET 10, C# |
| API | ASP.NET Core Minimal APIs |
| Documentación de la API | `Microsoft.AspNetCore.OpenApi` + `Scalar.AspNetCore` |
| Identidad | ASP.NET Core Identity |
| Autenticación | JWT Bearer, refresh tokens rotativos, recuperación de contraseña |
| Persistencia | Entity Framework Core 10 + `Npgsql.EntityFrameworkCore.PostgreSQL` |
| Base de datos | PostgreSQL 17 |
| Nombres en la base | `EFCore.NamingConventions` (`snake_case`) |
| Correo | Puerto propio con adaptador SMTP (MailKit); Mailpit en desarrollo |
| Pruebas | xUnit, `Microsoft.AspNetCore.Mvc.Testing`, `Testcontainers.PostgreSql` |
| Entorno local | Compose (Docker o Podman) |

No se usan librerías de mediador: los casos de uso son clases invocadas directamente.

## 3. Arquitectura hexagonal

```
        Adaptadores de entrada                      Adaptadores de salida
        ┌───────────────┐                           ┌──────────────────────┐
HTTP ──▶│      Api      │──▶ ┌─────────────────┐ ◀──│    Infrastructure    │──▶ PostgreSQL
        │ endpoints,    │    │   Application   │    │ EF Core, Identity,   │──▶ SMTP
        │ DTOs, authz   │    │ casos de uso,   │    │ JWT, correo, reloj   │
        └───────────────┘    │ puertos         │    └──────────────────────┘
                             │   ┌─────────┐   │
                             │   │ Domain  │   │
                             │   └─────────┘   │
                             └─────────────────┘
```

### Estructura de la solución

```
BuenaOnda.slnx
src/
  BuenaOnda.Domain/           Entidades, objetos de valor, reglas y errores de dominio
  BuenaOnda.Application/      Casos de uso y puertos
  BuenaOnda.Infrastructure/   Adaptadores: persistencia, identidad, correo, tokens
  BuenaOnda.Api/              Adaptador HTTP y composición
tests/
  BuenaOnda.Domain.Tests/
  BuenaOnda.Integration.Tests/
```

Dentro de cada proyecto, el código se agrupa por módulo (`Sales/`, `Cash/`, `Inventory/`), no por tipo técnico.

### Reglas de dependencia

| Proyecto | Puede referenciar | No puede referenciar |
|---|---|---|
| `Domain` | Solo la biblioteca base de .NET | Cualquier paquete o proyecto |
| `Application` | `Domain` y `Microsoft.Extensions.DependencyInjection.Abstractions` (solo para registrar casos de uso) | EF Core, ASP.NET Core, Identity, Npgsql |
| `Infrastructure` | `Application`, `Domain` | `Api` |
| `Api` | `Application`, `Infrastructure` (solo para componer) | Acceso directo a `DbContext` desde endpoints |

Las referencias entre proyectos hacen cumplir estas reglas. Una sola prueba verifica que `Domain` no dependa de paquetes externos.

### Dominio agnóstico

- Sin atributos de EF Core ni `DataAnnotations`, sin tipos de Identity, sin `ILogger`.
- El dominio no conoce al usuario de Identity: usa solo su identificador (`UserId`).
- Las invariantes viven en las entidades. Un objeto de dominio no puede quedar en estado inválido.
- La hora actual y el usuario actual llegan como parámetros o por puertos.
- El mapeo a tablas se define en `Infrastructure` con Fluent API.

### Puertos comunes

| Puerto | Responsabilidad |
|---|---|
| `IUnitOfWork` | Transacción de un caso de uso |
| Repositorios por agregado | Carga y guardado |
| `ICurrentUser` | Usuario y rol de la solicitud |
| `IAuditWriter` | Eventos de auditoría |
| `IEmailSender` | Envío de correo |
| `TimeProvider` (.NET) | Fecha y hora |
| `IRestaurantCalendar` | Fechas sin hora en la zona del restaurante |

## 4. Base de datos y migraciones

- **Las migraciones de EF Core son la fuente de verdad.** El SQL v1.1 es la referencia que deben reproducir.
- Cada módulo agrega solo sus tablas. Algunas restricciones de `stock_movements` y `cash_register_entries` se amplían en módulos posteriores.
- Los nombres de tablas, columnas, restricciones e índices coinciden con el SQL de referencia (`snake_case`).
- Las claves primarias se nombran `<tabla>_pkey`, como las genera el SQL de referencia.
- El historial de migraciones conserva el nombre por defecto, `__EFMigrationsHistory`.
- Lo que Fluent API no exprese (índices sobre `LOWER(...)`, algunas claves foráneas compuestas) se escribe con SQL en la migración.
- Las claves foráneas de entidades de dominio hacia `users` (`UserId`) también se agregan en la migración: EF Core no relaciona ese tipo con la clave de Identity.
- Las claves foráneas que el SQL de referencia deja sin índice se declaran en `ReferenceForeignKeyIndexConvention`.
- No se editan migraciones ya integradas: se agrega una nueva.
- `uq_recipe_items_menu_item_ingredient` y `uq_purchase_orders_order_number` son restricciones `UNIQUE` creadas con SQL, pero EF Core las modela como índices: cambiarlas requiere SQL en la migración.
- Sin triggers, funciones ni procedimientos.
- En producción se aplica un script generado con `dotnet ef migrations script --idempotent`, no migración automática al arrancar.

### Diferencias aprobadas respecto del SQL v1.1

| Cambio | Motivo |
|---|---|
| `users` adopta la forma de ASP.NET Identity | Seguridad y bloqueo de cuentas |
| `users.access_role` se reemplaza por `roles` y `user_roles` | Roles de Identity |
| `users.email_verified_at` se reemplaza por `email_confirmed` | Campo propio de Identity |
| Se agregan `user_claims`, `role_claims`, `user_logins`, `user_tokens` | Tablas de Identity |
| Se elimina `password_reset_tokens` | Identity genera tokens firmados sin tabla |
| Se agrega `data_protection_keys` | Los tokens deben sobrevivir reinicios |
| El índice único de email pasa de `LOWER(email)` a `normalized_email` | Normalización propia de Identity |

El modelo final tiene 33 tablas, más el historial de migraciones.

## 5. Convenciones

### Código

- Identificadores en inglés; documentación y mensajes al usuario en español.
- `Nullable` habilitado y advertencias tratadas como errores.
- Versiones de paquetes centralizadas en `Directory.Packages.props`.
- Operaciones de E/S asíncronas con `CancellationToken`.

### Datos numéricos

| Dato | Tipo | Precisión en base |
|---|---|---|
| Importes | `decimal` | 2 decimales |
| Precio unitario de ingredientes y compras | `decimal` | 4 decimales |
| Cantidad vendida | `decimal` | 3 decimales |
| Stock y recetas | `decimal` | 4 decimales |

Nunca `float` ni `double`. Redondeo con `MidpointRounding.AwayFromZero` (ver supuesto S-01). Las fechas se guardan en UTC; las fechas sin hora se evalúan en la zona horaria del restaurante. Los valores de fecha por defecto del SQL se conservan en la base, pero la aplicación asigna siempre la fecha a partir de `TimeProvider`.

### API

- Prefijo `/api/v1`, recursos en plural, JSON en `camelCase`, enumerados como texto en `UPPER_SNAKE_CASE` (`CASH_IN`).
- Cada regla de validación declara su mensaje en español (`ErrorMessage`).
- Errores en formato `ProblemDetails` con un código estable (`sales.already_completed`).

| Situación | Código HTTP |
|---|---|
| Formato o datos inválidos | 400 |
| Sin autenticación / sin permiso | 401 / 403 |
| Recurso inexistente | 404 |
| Conflicto de estado, unicidad o concurrencia | 409 |
| Regla de negocio incumplida | 422 |
| Cuenta bloqueada (mismo mensaje que credenciales inválidas) | 401 |
| Límite de solicitudes superado | 429 |

- Listados paginados: `page` (por defecto 1) y `pageSize` (por defecto 20, máximo 100; un valor mayor devuelve 400).
- Todo endpoint declara autorización, respuestas posibles y descripción para Scalar.

### Transacciones y concurrencia

- Un caso de uso equivale a una transacción, incluida su auditoría.
- La transacción se revierte ante una excepción o un resultado de fallo. Un fallo solo se confirma si el caso de uso lo pide de forma explícita (intentos de sesión fallidos, reutilización de tokens).
- Concurrencia optimista en agregados editables, usando `xmin` como versión. Los usuarios usan el `concurrency_stamp` de Identity.
- El stock se actualiza de forma atómica, bloqueando ingredientes en orden de `id` para evitar interbloqueos.
- Toda operación que escriba en una caja bloquea la fila de la sesión y verifica que siga abierta.

## 6. Roles y permisos

| Operación | ADMIN | CASHIER |
|---|---|---|
| Usuarios | Sí | No |
| Configuración y empleados (alta y edición) | Sí | Solo lectura |
| Catálogo, mesas, descuentos (alta y edición) | Sí | Solo lectura |
| Inventario, recetas, compras | Sí | No |
| Medios de pago (alta y edición) | Sí | Solo lectura |
| Abrir y cerrar caja, movimientos manuales | Sí | Sí (S-02) |
| Ventas, líneas, descuentos aplicados, cobros | Sí | Sí |
| Cancelar una venta abierta | Sí | Sí (S-02) |
| **Solicitar** anulaciones, cortesías y reintegros | Sí | Sí |
| **Confirmar** anulaciones, cortesías y reintegros | Sí | No |
| Consultar auditoría | Sí | No |
| Reportes de ventas y exportación a Excel | Sí | No |
| Catálogo público (`/api/v1/public`) y carta web `/menu` | Sin autenticación | Sin autenticación |

## 7. Método de trabajo

**Prioridad: entregas rápidas y funcionales por encima de las pruebas.**

### Ramas

- El repositorio remoto es `origin`: <https://github.com/jonasmz/FF-CBO.git>.
- No se usa CI/CD: la verificación se hace en local.
- `main` es la fuente de verdad: contiene lo aprobado y es lo que corre en producción.
- `staging` es lo que corre en la VM de testing: todo cambio se integra primero ahí (ver [Entornos](despliegue.md#entornos)).
- Cada especificación se desarrolla en su propia rama, creada desde `main`: `spec/NN-nombre` (`spec/00-fundamentos`).
- Una spec empieza cuando sus dependencias ya están integradas en `main`.
- No se hacen commits de código directamente en `main`. Las correcciones posteriores van en una rama `fix/descripcion`.
- Los cambios de documentación ajenos a una spec pueden ir directo a `staging`.

### Paso por testing

1. Integrar la rama en `staging` con `git merge --no-ff`.
2. Actualizar la VM de testing desde `staging` y probar.
3. Con el visto bueno, integrar `staging` en `main`, hacer push y actualizar producción.

`staging` pasa entera a `main`: lo que no se apruebe se corrige o se revierte en `staging` antes de promover.

### Ciclo de una spec

1. Crear la rama desde `main`.
2. Validar los supuestos que afecten a la spec.
3. Desarrollar las etapas en orden, con al menos un commit por etapa: dominio, caso de uso, adaptadores y endpoint.
4. Verificar cada etapa y marcarla en el [roadmap](roadmap.md). Actualizar la especificación si algo cambió.
5. Cuando la spec cumpla su definición de terminado, integrarla en `staging` con `git merge --no-ff`.
6. Comprobar en `staging` que compila, pasan las pruebas y la API arranca; probar en la VM de testing y, con el visto bueno, promover a `main`. Luego eliminar la rama.

### Definición de terminado

**Etapa**

- [ ] Cumple su "Hecho cuando", comprobado ejecutando la API (Scalar o archivo `.http`).
- [ ] Compila sin advertencias y las pruebas existentes pasan.

**Spec, antes de integrar en `staging`**

- [ ] Todas las etapas terminadas y los criterios de aceptación cumplidos.
- [ ] Pruebas mínimas de la spec en verde.
- [ ] Migración revisada contra el SQL de referencia.
- [ ] Endpoints documentados en Scalar y operaciones sensibles auditadas.
- [ ] Sin secretos en el repositorio ni en los logs.

### Economía de verificación y contexto

- Cada etapa se verifica solo con la compilación, las pruebas existentes y su "Hecho cuando". No se crean arneses temporales ni comprobaciones adicionales salvo pedido expreso.
- La revisión de un trabajo delegado se limita al estado de git, la compilación y las pruebas; los diffs se leen por partes y solo si algo lo justifica.
- Los informes son breves.
- Se usa un agente solo cuando se pide; los agentes no delegan en otros.
- Conviene iniciar una sesión limpia (`/clear`) antes de cada etapa o spec: el estado queda en git, el roadmap y las especificaciones.

### Pruebas mínimas

No se busca cobertura amplia. Solo se escriben:

| Nivel | Qué se prueba |
|---|---|
| Dominio | Cálculos de dinero y stock: totales y descuentos, consumo por receta, efectivo esperado, límites de anulaciones y reintegros |
| Integración | Un recorrido principal por spec contra PostgreSQL 17 real, incluida la aplicación de migraciones |

- Las reglas restantes se verifican manualmente.
- Un defecto corregido suma una prueba solo si afecta dinero o stock.
- La concurrencia se resuelve en el diseño (bloqueos, índices únicos, versión de fila), sin exigir pruebas automatizadas.
- No se usa el proveedor en memoria de EF Core: no aplica las restricciones.

## 8. Configuración

| Clave | Uso |
|---|---|
| `ConnectionStrings:Default` | PostgreSQL |
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:SigningKey` | Emisión y validación de JWT |
| `Jwt:AccessTokenMinutes`, `Jwt:RefreshTokenDays` | Duraciones (15 minutos y 7 días por defecto) |
| `Email:Host`, `Email:Port`, `Email:From` | Servidor SMTP y remitente |
| `Email:UserName`, `Email:Password` | Credenciales SMTP, si el servidor las pide |
| `Email:Security` | Cifrado SMTP: `StartTls` (por defecto), `SslOnConnect` o `None` |
| `Auth:PasswordResetUrl` | URL del cliente que recibe el token |
| `Auth:Lockout:MaxFailedAttempts`, `Auth:Lockout:Minutes` | Bloqueo de cuentas (5 intentos y 15 minutos por defecto) |
| `Auth:RateLimit:PermitLimit`, `Auth:RateLimit:WindowSeconds` | Solicitudes a `/auth` por IP (20 cada 60 segundos por defecto) |
| `Restaurant:TimeZone` | `America/Argentina/Buenos_Aires` por defecto |
| `OpenApi:Enabled` | Publica OpenAPI y Scalar. Sin valor, solo en desarrollo |
| `ReverseProxy:KnownProxies` | IP de los proxies cuyas cabeceras reenviadas se aceptan, separadas por comas. Vacía: ninguna |
| `Cors:AllowedOrigins` | Orígenes web admitidos, separados por comas. Vacía: ninguno |
| `DataProtection:CertificatePath`, `DataProtection:CertificatePassword` | Certificado PKCS#12 que cifra las claves; obligatorio en producción |
| `Seed:AdminEmail`, `Seed:AdminPassword` | Administrador inicial |

En desarrollo, los secretos van en `dotnet user-secrets`; en producción, en variables de entorno o un gestor de secretos.

## 9. Supuestos a validar

Reglas que el esquema y las decisiones tomadas no definen. Las especificaciones las usan así hasta que se confirmen.

| ID | Supuesto | Spec |
|---|---|---|
| S-01 | Redondeo "mitad hacia arriba" (alejándose de cero) | Todas |
| S-02 | Confirmado: CASHIER abre y cierra caja, registra movimientos manuales y cancela ventas abiertas | 07, 08 |
| S-03 | Confirmado: al recibir una compra, el costo del ingrediente pasa a ser el último precio de compra | 06 |
| S-04 | Confirmado: cada descuento se calcula sobre el subtotal y se recalcula mientras la venta esté abierta | 08 |
| S-05 | Confirmado: se puede cobrar una venta abierta o completada, sin superar el saldo | 08 |
| S-06 | Confirmado: no se puede cancelar una venta con cobros registrados | 08 |
| S-07 | Confirmado: el importe de una anulación o cortesía de línea descuenta la parte proporcional del descuento | 09 |
| S-08 | Confirmado: un ajuste posterior a completar no puede superar el saldo pendiente; lo ya cobrado se devuelve con un reintegro | 09 |
| S-09 | Confirmado: la confirmación del reintegro registra sus devoluciones de dinero en la misma operación | 09 |
| S-10 | Confirmado: el reintegro no puede superar lo cobrado y aún no devuelto; el tope es global y se devuelve por cualquier medio activo | 09 |
| S-11 | Los cobros se fechan por `paid_at` y las ventas por `completed_at`; la deuda es una foto de hoy y no depende del período | 11 |
| S-12 | No hay clientes: la deuda se reparte por el empleado de la venta, y sin empleado va aparte | 11 |
| S-13 | La tendencia compara con el período anterior de igual longitud | 11 |
| S-14 | Excel con `DocumentFormat.OpenXml` y PDF con QuestPDF; hay que confirmar que su licencia Community cubre este uso y que funcionan en la imagen de contenedor | 11 |
| S-15 | El margen teórico usa el costo actual de los ingredientes (S-03) y es solo informativo | 11 |

> **S-06 cubre un vacío del modelo.** Si una venta abierta tiene un cobro anticipado, el esquema no ofrece cómo devolver el dinero sin generar un asiento `REFUND`, y una venta cancelada no genera asientos. Por eso hay que completarla y reintegrarla.
