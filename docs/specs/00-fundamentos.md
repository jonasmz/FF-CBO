# SPEC-00: Fundamentos de la solución

**Depende de:** nada · **Tablas:** ninguna · **Hito:** H1

## Objetivo

Dejar una solución .NET 10 con arquitectura hexagonal, base de datos local, API documentada y pruebas mínimas, sobre la que se construyan los módulos.

## Alcance

Incluye estructura, reglas de dependencia, `DbContext`, manejo de errores, OpenAPI con Scalar y observabilidad mínima.
No incluye funcionalidad de negocio, autenticación ni CI/CD.

## Requisitos

| ID | Requisito |
|---|---|
| RF-00-01 | La solución compila sin advertencias |
| RF-00-02 | El dominio no tiene dependencias externas |
| RF-00-03 | Un solo comando levanta PostgreSQL 17 y el servidor de correo de desarrollo |
| RF-00-04 | Los errores se devuelven como `ProblemDetails` sin exponer detalles internos |
| RF-00-05 | La documentación interactiva está disponible en `/scalar` |

## Diseño

| Capa | Elementos |
|---|---|
| Domain | Tipo base de entidad, `DomainError` y resultado de operación |
| Application | `IUnitOfWork`, `ICurrentUser`, paginación, registro de casos de uso |
| Infrastructure | `BuenaOndaDbContext`, unidad de trabajo, registro de dependencias |
| Api | Composición, grupos de endpoints por módulo, errores, OpenAPI, salud |

Decisiones:

- `BuenaOndaDbContext` es único, para que Identity y el negocio compartan transacción.
- OpenAPI con `AddOpenApi` y `MapOpenApi`; interfaz con `MapScalarApiReference`.
- `/scalar` y el documento OpenAPI se publican en desarrollo. Fuera de él quedan deshabilitados salvo configuración explícita.
- Los enumerados en `UPPER_SNAKE_CASE` se configuran en el JSON de la API (cuerpos y documento OpenAPI). Los parámetros de ruta y de consulta no pasan por ese conversor: la primera spec que reciba un enumerado por ellos debe resolverlo.

## API

| Método y ruta | Descripción | Acceso |
|---|---|---|
| `GET /health/live` | El proceso responde | Anónimo |
| `GET /health/ready` | La base está disponible | Anónimo |

## Etapas

### Etapa 1: solución y reglas de arquitectura

- [x] `git init`, `.gitignore`, `.editorconfig`.
- [x] `BuenaOnda.slnx` con los cuatro proyectos de `src/` y los dos de `tests/`.
- [x] `global.json` (SDK 10), `Directory.Build.props` (nulabilidad, advertencias como errores) y `Directory.Packages.props`.
- [x] Referencias entre proyectos según la guía.
- [x] Prueba única de que `Domain` no depende de paquetes externos.

**Hecho cuando:** `dotnet build` y `dotnet test` pasan.

### Etapa 2: persistencia y entorno local

- [x] `compose.yaml` con `postgres:17` (volumen y verificación de salud) y Mailpit.
- [x] `BuenaOndaDbContext` con Npgsql y convención `snake_case`.
- [x] Implementación de `IUnitOfWork`.
- [x] Herramienta `dotnet-ef` en el manifiesto local.
- [x] Migración inicial vacía.
- [x] Registro de dependencias de `Application` e `Infrastructure`.
- [x] Base de pruebas de integración con `Testcontainers.PostgreSql` que aplica las migraciones.

**Hecho cuando:** una prueba de integración levanta PostgreSQL 17, migra y se conecta.

### Etapa 3: API transversal y Scalar

- [x] Tipo base de entidad en `Domain`, con identificador e igualdad por identidad.
- [x] `DomainError` en `Domain`, con código estable (`sales.already_completed`), mensaje y tipo: validación, inexistente, conflicto o regla de negocio.
- [x] Resultado de operación en `Domain`: éxito con valor o fallo con un `DomainError`.
- [x] Ajuste de `IUnitOfWork`: revertir cuando el resultado es un fallo, salvo que el caso de uso pida confirmarlo de forma explícita.
- [x] La API no arranca si falta la cadena de conexión.
- [x] Puerto `ICurrentUser` en `Application` (identificador de usuario, rol y si está autenticado). Solo el contrato: la implementación con los claims del JWT se hace en la spec 01.
- [x] Paginación en `Application`: solicitud (`page`, por defecto 1; `pageSize`, por defecto 20 y máximo 100; un valor mayor devuelve 400) y respuesta con elementos y total.
- [x] Composición de la API y grupos de endpoints por módulo.
- [x] Manejador global de excepciones y traducción de errores de dominio a códigos HTTP: validación 400, inexistente 404, conflicto 409, regla de negocio 422.
- [x] Traducción de violaciones de unicidad y concurrencia a 409.
- [x] Validación de las solicitudes.
- [x] OpenAPI y Scalar.
- [x] Logs estructurados con identificador de correlación.
- [x] Endpoints de salud.

**Hecho cuando:** `/scalar` muestra la API, `/health/ready` responde según el estado de la base y cada tipo de `DomainError` tiene asignado en la traducción el código HTTP de la guía (esto último se comprueba revisando el código).

### Etapa 4: arranque documentado

- [x] Enumerados de la API en `UPPER_SNAKE_CASE`.
- [x] `README.md` con los pasos para levantar, migrar y probar el proyecto.
- [x] Verificación de que el modelo no tenga cambios sin migración (`dotnet ef migrations has-pending-model-changes`).

**Hecho cuando:** el proyecto se levanta desde una copia limpia siguiendo el README.

## Criterios de aceptación

- Los requisitos RF-00-01 a RF-00-05 tienen una verificación o un paso documentado.
- No hay secretos versionados.
