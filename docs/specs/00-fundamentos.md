# SPEC-00: Fundamentos de la solución

**Depende de:** nada · **Tablas:** ninguna · **Hito:** H1

## Objetivo

Dejar una solución .NET 10 con arquitectura hexagonal, base de datos local, API documentada y pruebas automatizadas, sobre la que se construyan los módulos.

## Alcance

Incluye estructura, reglas de dependencia, `DbContext`, manejo de errores, OpenAPI con Scalar, observabilidad mínima y CI.
No incluye funcionalidad de negocio ni autenticación.

## Requisitos

| ID | Requisito |
|---|---|
| RF-00-01 | La solución compila sin advertencias |
| RF-00-02 | El dominio no tiene dependencias externas y una prueba lo verifica |
| RF-00-03 | Un solo comando levanta PostgreSQL 17 y el servidor de correo de desarrollo |
| RF-00-04 | Los errores se devuelven como `ProblemDetails` sin exponer detalles internos |
| RF-00-05 | La documentación interactiva está disponible en `/scalar` |

## Diseño

| Capa | Elementos |
|---|---|
| Domain | Tipo base de entidad, `DomainError` y resultado de operación |
| Application | `IUnitOfWork`, `ICurrentUser`, paginación |
| Infrastructure | `BuenaOndaDbContext`, unidad de trabajo, registro de dependencias |
| Api | Composición, grupos de endpoints por módulo, errores, OpenAPI, salud |

Decisiones:

- `BuenaOndaDbContext` es único, para que Identity y el negocio compartan transacción.
- OpenAPI con `AddOpenApi` y `MapOpenApi`; interfaz con `MapScalarApiReference`.
- `/scalar` y el documento OpenAPI se publican en desarrollo. Fuera de él quedan deshabilitados salvo configuración explícita.

## API

| Método y ruta | Descripción | Acceso |
|---|---|---|
| `GET /health/live` | El proceso responde | Anónimo |
| `GET /health/ready` | La base está disponible | Anónimo |

## Etapas

### Etapa 1: solución y reglas de arquitectura

- [ ] `git init`, `.gitignore`, `.editorconfig`.
- [ ] `BuenaOnda.slnx` con los cuatro proyectos de `src/` y los cuatro de `tests/`.
- [ ] `global.json` (SDK 10), `Directory.Build.props` (nulabilidad, advertencias como errores) y `Directory.Packages.props`.
- [ ] Referencias entre proyectos según la guía.
- [ ] Pruebas de arquitectura para cada regla de dependencia.

**Hecho cuando:** `dotnet build` y `dotnet test` pasan, y agregar EF Core al dominio hace fallar una prueba.

### Etapa 2: persistencia y entorno local

- [ ] `compose.yaml` con `postgres:17` (volumen y verificación de salud) y Mailpit.
- [ ] `BuenaOndaDbContext` con Npgsql y convención `snake_case`.
- [ ] Implementación de `IUnitOfWork`.
- [ ] Herramienta `dotnet-ef` en el manifiesto local.
- [ ] Base de pruebas de integración con `Testcontainers.PostgreSql` que aplica las migraciones.

**Hecho cuando:** una prueba de integración levanta PostgreSQL 17, migra y se conecta.

### Etapa 3: API transversal y Scalar

- [ ] Manejador global de excepciones y traducción de errores de dominio a códigos HTTP.
- [ ] Traducción de violaciones de unicidad y concurrencia a 409.
- [ ] Validación de las solicitudes.
- [ ] OpenAPI y Scalar.
- [ ] Logs estructurados con identificador de correlación.
- [ ] Endpoints de salud.

**Hecho cuando:** `/scalar` muestra la API y `/health/ready` responde según el estado de la base.

### Etapa 4: integración continua

- [ ] Flujo que restaura, compila, verifica formato y ejecuta pruebas.
- [ ] Verificación de que el modelo no tenga cambios sin migración (`dotnet ef migrations has-pending-model-changes`).
- [ ] `README.md` con los pasos para levantar el proyecto.

**Hecho cuando:** el flujo pasa en limpio y una persona nueva levanta el proyecto siguiendo el README.

## Criterios de aceptación

- Los requisitos RF-00-01 a RF-00-05 tienen una verificación automatizada o un paso documentado.
- No hay secretos versionados.
