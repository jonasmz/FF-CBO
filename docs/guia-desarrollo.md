# Guía de desarrollo: Buffet MVP (Buena Onda)

API REST para la operación de un único restaurante: ventas de mesa y directas, caja, inventario con recetas, compras, usuarios y auditoría.

## 1. Documentos del proyecto

| Documento | Contenido |
|---|---|
| [Roadmap](roadmap.md) | Hitos, orden y avance |
| [Especificaciones](specs/) | Una por módulo, con sus etapas de desarrollo |
| [Resumen del esquema](../reqs/resumen_esquema.md) | Tablas y reglas de datos |
| [Esquema SQL v1.1](../reqs/buffet_mvp_postgres.sql) | Referencia del modelo de datos |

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
  BuenaOnda.Application.Tests/
  BuenaOnda.Integration.Tests/
  BuenaOnda.Architecture.Tests/
```

Dentro de cada proyecto, el código se agrupa por módulo (`Sales/`, `Cash/`, `Inventory/`), no por tipo técnico.

### Reglas de dependencia

| Proyecto | Puede referenciar | No puede referenciar |
|---|---|---|
| `Domain` | Solo la biblioteca base de .NET | Cualquier paquete o proyecto |
| `Application` | `Domain` | EF Core, ASP.NET Core, Identity, Npgsql |
| `Infrastructure` | `Application`, `Domain` | `Api` |
| `Api` | `Application`, `Infrastructure` (solo para componer) | Acceso directo a `DbContext` desde endpoints |

Las pruebas de arquitectura verifican estas reglas y deben fallar la compilación en CI si se rompen.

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

## 4. Base de datos y migraciones

- **Las migraciones de EF Core son la fuente de verdad.** El SQL v1.1 es la referencia que deben reproducir.
- Cada módulo agrega solo sus tablas. Algunas restricciones de `stock_movements` y `cash_register_entries` se amplían en módulos posteriores.
- Los nombres de tablas, columnas, restricciones e índices coinciden con el SQL de referencia (`snake_case`).
- Lo que Fluent API no exprese (índices sobre `LOWER(...)`, algunas claves foráneas compuestas) se escribe con SQL en la migración.
- No se editan migraciones ya integradas: se agrega una nueva.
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

Nunca `float` ni `double`. Redondeo con `MidpointRounding.AwayFromZero` (ver supuesto S-01). Las fechas se guardan en UTC; las fechas sin hora se evalúan en la zona horaria del restaurante.

### API

- Prefijo `/api/v1`, recursos en plural, JSON en `camelCase`, enumerados como texto.
- Errores en formato `ProblemDetails` con un código estable (`sales.already_completed`).

| Situación | Código HTTP |
|---|---|
| Formato o datos inválidos | 400 |
| Sin autenticación / sin permiso | 401 / 403 |
| Recurso inexistente | 404 |
| Conflicto de estado, unicidad o concurrencia | 409 |
| Regla de negocio incumplida | 422 |

- Listados paginados (`page`, `pageSize`, máximo 100).
- Todo endpoint declara autorización, respuestas posibles y descripción para Scalar.

### Transacciones y concurrencia

- Un caso de uso equivale a una transacción, incluida su auditoría.
- Concurrencia optimista en agregados editables, usando `xmin` como versión.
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

## 7. Flujo de trabajo

1. Tomar la siguiente etapa del [roadmap](roadmap.md).
2. Validar los supuestos de la especificación que afecten a esa etapa.
3. Crear una rama `spec-XX/etapa-N-descripcion`.
4. Desarrollar de adentro hacia afuera: dominio, caso de uso, adaptadores, endpoint.
5. Escribir las pruebas junto al código.
6. Cumplir la definición de terminado y abrir el pull request.
7. Marcar la etapa en el roadmap y actualizar la especificación si algo cambió.

### Definición de terminado

- [ ] Cumple el "Hecho cuando" de la etapa.
- [ ] Reglas de negocio cubiertas con pruebas de dominio o de aplicación.
- [ ] Endpoints y persistencia cubiertos con pruebas de integración contra PostgreSQL 17.
- [ ] Pruebas de arquitectura en verde.
- [ ] Migración revisada contra el SQL de referencia.
- [ ] Endpoints visibles y documentados en Scalar.
- [ ] Operaciones sensibles auditadas.
- [ ] Sin secretos en el repositorio ni en los logs.

### Estrategia de pruebas

| Nivel | Qué prueba | Dependencias |
|---|---|---|
| Dominio | Invariantes, cálculos, transiciones de estado | Ninguna |
| Aplicación | Orquestación y permisos | Puertos simulados |
| Integración | HTTP, migraciones, restricciones, concurrencia | PostgreSQL 17 real |
| Arquitectura | Dependencias entre capas | Ensamblados |

No se usa el proveedor en memoria de EF Core: no aplica las restricciones.

## 8. Configuración

| Clave | Uso |
|---|---|
| `ConnectionStrings:Default` | PostgreSQL |
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:SigningKey` | Emisión y validación de JWT |
| `Jwt:AccessTokenMinutes`, `Jwt:RefreshTokenDays` | Duraciones (15 minutos y 7 días por defecto) |
| `Email:Host`, `Email:Port`, `Email:From`, credenciales | SMTP |
| `Auth:PasswordResetUrl` | URL del cliente que recibe el token |
| `Restaurant:TimeZone` | `America/Argentina/Buenos_Aires` por defecto |
| `Seed:AdminEmail`, `Seed:AdminPassword` | Administrador inicial |

En desarrollo, los secretos van en `dotnet user-secrets`; en producción, en variables de entorno o un gestor de secretos.

## 9. Supuestos a validar

Reglas que el esquema y las decisiones tomadas no definen. Las especificaciones las usan así hasta que se confirmen.

| ID | Supuesto | Spec |
|---|---|---|
| S-01 | Redondeo "mitad hacia arriba" (alejándose de cero) | Todas |
| S-02 | CASHIER abre y cierra caja, registra movimientos manuales y cancela ventas abiertas | 07, 08 |
| S-03 | Al recibir una compra, el costo del ingrediente pasa a ser el último precio de compra | 06 |
| S-04 | Cada descuento se calcula sobre el subtotal y se recalcula mientras la venta esté abierta | 08 |
| S-05 | Se puede cobrar una venta abierta o completada, sin superar el saldo | 08 |
| **S-06** | **No se puede cancelar una venta con cobros registrados** | 08 |
| S-07 | El importe de una anulación o cortesía de línea descuenta la parte proporcional del descuento | 09 |
| S-08 | Un ajuste posterior a completar no puede superar el saldo pendiente; lo ya cobrado se devuelve con un reintegro | 09 |
| S-09 | La confirmación del reintegro registra sus devoluciones de dinero en la misma operación | 09 |
| S-10 | El reintegro no puede superar lo cobrado y aún no devuelto | 09 |

> **S-06 es un vacío del modelo.** Si una venta abierta tiene un cobro anticipado y debe cancelarse, el esquema no ofrece cómo devolver el dinero sin generar un asiento `REFUND`, y una venta cancelada no genera asientos. Con el supuesto actual, habría que completar la venta y reintegrarla. Conviene decidirlo antes de empezar la spec 08.
