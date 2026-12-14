# Roadmap del frontend

El orden respeta las dependencias y deja primero lo que permite vender. Cada spec se desarrolla en su rama y se integra en `main` según el [método de trabajo](guia.md#7-método-de-trabajo). Sin fechas ni estimaciones.

## Hitos

| Hito | Objetivo | Specs | Entregable |
|---|---|---|---|
| **W1. Plataforma** | Base, datos de prueba y acceso | F00, F01 | Cada rol inicia sesión y ve su menú |
| **W2. Datos maestros** | Configurar el restaurante | F02, F03 | Empleados, menú, mesas, descuentos y medios administrables |
| **W3. Operación** | Vender y cobrar | F04, F05 | Jornada completa desde la interfaz |
| **W4. Reversas** | Corregir ventas con control | F06 | Solicitud y aprobación |
| **W5. Gestión** | Abastecimiento y control | F07, F08 | Inventario, compras, auditoría y panel |
| **W6. Cierre** | Producción | F09 | Versión desplegable |
| **W7. Reportes** | Panel de gestión | F13 | Indicadores, gráficos, cobros y deudas, descargas |

## Dependencias

```
F00 ─▶ F01 ─▶ F02 ─┬─▶ F03 ─┬─▶ F05 ─▶ F06 ─▶ F08 ─▶ F09
                   └─▶ F04 ─┘                         ▲
                        F03 ─▶ F07 ───────────────────┘
```

Pueden avanzar en paralelo: F03 y F04; F07 respecto de F04 a F06 y F08.

## Avance

Una etapa se marca cuando su [fixture](fixtures.md) pasa. **Verificación:** `Auto` incluye `pnpm fixtures:verify` además de los pasos manuales. **Continúa** indica que parte del estado que deja el fixture indicado.

### W1. Plataforma

| Hecha | Etapa | Fixture | Datos | Verificación |
|---|---|---|---|---|
| ☑ | [F00](specs/F00-fundamentos.md) 1: importar la plantilla | FX-00-01 | — | Manual |
| ☑ | F00 2: limpieza y marca | FX-00-02 | — | Manual |
| ☑ | F00 3: comunicación y componentes | FX-00-03 | `base` | Manual |
| ☑ | F00 4: fixtures | FX-00-04 | `reversas` | Auto |
| ☑ | **F00 integrada en `main`** (`spec/f00-fundamentos-web`) | | | |
| ☑ | [F01](specs/F01-identidad-acceso.md) 1: inicio y cierre de sesión | FX-01-01 | `identidad` | Manual |
| ☑ | F01 2: renovación, guardas y menú | FX-01-02 | `identidad` | Manual |
| ☑ | F01 3: contraseñas | FX-01-03 | `identidad` | Manual |
| ☑ | F01 4: usuarios | FX-01-04 | `identidad` | Auto |
| ☑ | **F01 integrada en `main`** (`spec/f01-identidad-acceso`) | | | |

### W2. Datos maestros

| Hecha | Etapa | Fixture | Datos | Verificación |
|---|---|---|---|---|
| ☑ | [F02](specs/F02-administracion.md) 1: configuración (API-01) | FX-02-01 | `maestros` | Manual |
| ☑ | F02 2: empleados | FX-02-02 | `volumen` | Manual |
| ☑ | F02 3: vínculo con usuarios | FX-02-03 | `maestros` | Auto |
| ☑ | **F02 integrada en `main`** (`spec/f02-administracion`) | | | |
| ☑ | [F03](specs/F03-catalogo.md) 1: categorías y mesas | FX-03-01 | `maestros` | Manual |
| ☑ | F03 2: productos | FX-03-02 | `maestros` | Auto |
| ☑ | F03 3: descuentos y medios de pago | FX-03-03 | `ventas` | Manual |
| ☑ | **F03 integrada en `main`** (`spec/f03-catalogo`) | | | |

### W3. Operación

| Hecha | Etapa | Fixture | Datos | Verificación |
|---|---|---|---|---|
| ☑ | [F04](specs/F04-caja.md) 1: apertura y caja actual | FX-04-01 | `maestros` | Auto |
| ☑ | F04 2: movimientos y asientos | FX-04-02 | Continúa FX-04-01 | Auto |
| ☑ | F04 3: cierre | FX-04-03 | Continúa FX-04-02 | Auto |
| ☑ | F04 4: historial y resumen | FX-04-04 | `reversas` | Manual |
| ☑ | **F04 integrada en `main`** (`spec/f04-caja`) | | | |
| ☑ | [F05](specs/F05-ventas.md) 1: salón y apertura | FX-05-01 | `jornada` | Manual |
| ☑ | F05 2: líneas | FX-05-02 | `jornada` | Auto |
| ☑ | F05 3: descuentos y cobros | FX-05-03 | Continúa FX-05-02 | Auto |
| ☑ | F05 4: completar y cancelar | FX-05-04 | Continúa FX-05-03 | Auto |
| ☑ | F05 5: listado | FX-05-05 | `ventas` | Manual |
| ☑ | **F05 integrada en `main`** (`spec/f05-ventas`) | | | |

### W4. Reversas

| Hecha | Etapa | Fixture | Datos | Verificación |
|---|---|---|---|---|
| ☑ | [F06](specs/F06-reversas.md) 1: filtros en la API (API-02) | FX-06-01 | `reversas` | Auto |
| ☑ | F06 2: solicitar ajustes | FX-06-02 | `ventas` | Auto |
| ☑ | F06 3: bandeja y confirmación | FX-06-03 | `reversas` | Auto |
| ☑ | F06 4: reintegros | FX-06-04 | Continúa FX-06-03 | Auto |
| ☑ | **F06 integrada en `main`** (`spec/f06-reversas`) | | | |

### W5. Gestión

| Hecha | Etapa | Fixture | Datos | Verificación |
|---|---|---|---|---|
| ☑ | [F07](specs/F07-inventario-compras.md) 1: ingredientes y movimientos | FX-07-01 | `inventario` | Auto |
| ☑ | F07 2: recetas | FX-07-02 | `inventario` | Auto |
| ☑ | F07 3: proveedores | FX-07-03 | `inventario` | Manual |
| ☑ | F07 4: órdenes y recepción | FX-07-04 | `inventario` | Auto |
| ☑ | **F07 integrada en `main`** (`spec/f07-inventario-compras`) | | | |
| ☑ | [F08](specs/F08-auditoria-inicio.md) 1: auditoría | FX-08-01 | `reversas` | Manual |
| ☑ | F08 2: panel de inicio | FX-08-02 | `reversas` | Manual |
| ☑ | **F08 integrada en `main`** (`spec/f08-auditoria-inicio`) | | | |

### W6. Cierre

| Hecha | Etapa | Fixture | Datos | Verificación |
|---|---|---|---|---|
| ☑ | [F09](specs/F09-cierre.md) 1: tablet y accesibilidad | FX-09-01 | `ventas` | Manual |
| ☑ | F09 2: despliegue | FX-09-02 | — | Manual |
| ☑ | F09 3: recorrido final | FX-09-03 | `maestros` | Manual |
| ☑ | **F09 integrada en `main`** (`spec/f09-cierre-web`) | | | |

### W7. Reportes

| Hecha | Etapa | Fixture | Datos | Verificación |
|---|---|---|---|---|
| ☐ | [F13](specs/F13-reportes.md) 1: estructura, filtros e indicadores | FX-13-01 | `reportes` | Manual |
| ☐ | F13 2: ventas y cobros | FX-13-02 | `reportes` | Manual |
| ☐ | F13 3: cobros y deudas | FX-13-03 | `reportes` | Manual |
| ☐ | F13 4: ventas ampliadas y descarga integral | FX-13-04 | `reportes` | Manual |
| ☐ | F13 5: caja y compras | FX-13-05 | `reportes` | Manual |
| ☐ | F13 6: gráficos | FX-13-06 | `reportes` | Manual |
| ☐ | F13 7: rango con fecha y hora | FX-13-07 | `reportes` | Manual |
| ☐ | **F13 integrada en `main`** (`spec/f13-reportes-web`) | | | |
| ☐ | [F12](specs/F12-combos.md) 1: gestión de combos (implementada, falta FX-12-01) | FX-12-01 | `maestros` | Manual |
| ☐ | F12 2: combos en la venta (implementada, falta FX-12-02) | FX-12-02 | `ventas` | Manual |
| ☐ | F12 3: ticket (implementada, falta FX-12-03) | FX-12-03 | `ventas` | Manual |
| ☐ | F12 4: combos en la carta pública (implementada, falta FX-12-04) | FX-12-04 | `maestros` | Manual |
| ☑ | **F12 integrada en `main`** (`spec/f12-combos-web`) | | | |

## Decisiones

Los [supuestos](guia.md#8-supuestos-a-validar) SF-01 a SF-12 están confirmados.

## Previsto para más adelante

| Función | Condición |
|---|---|
| Impresión de tickets y comandas (SF-04) | Ticket de venta en [F10](specs/F10-impresion.md), con un agente local; el agente se descarga desde Administración y se instala como servicio ([guía](../impresora.md)); las comandas siguen pendientes |

## Defectos pendientes

Se corrigen al terminar el MVP, cada uno en una rama `fix/descripcion`.

Ninguno.

## Fuera de este plan

Modo sin conexión, pantalla de cocina, reportes programados, actualización en tiempo real, otros idiomas, diseño optimizado para teléfono y pruebas automatizadas de extremo a extremo.
