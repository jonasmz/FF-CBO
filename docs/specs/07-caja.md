# SPEC-07: Caja y medios de pago

**Depende de:** 02 · **Hito:** H4 · **Tablas:** `payment_methods`, `cash_register_sessions`, `cash_register_entries`

## Objetivo

Abrir y cerrar la caja, registrar movimientos manuales de efectivo y hacer el arqueo.

## Alcance

Incluye medios de pago, sesiones, `CASH_IN`, `CASH_OUT` y cierre. Los asientos de venta van en la spec 08 y las reversas en la 09.
No incluye varias cajas simultáneas ni reapertura.

## Reglas de negocio

| ID | Regla |
|---|---|
| RN-07-01 | Solo puede haber una sesión abierta |
| RN-07-02 | El monto inicial es mayor o igual que 0 |
| RN-07-03 | Una sesión cerrada no admite asientos, cobros ni devoluciones, y no se reabre |
| RN-07-04 | `CASH_IN` es positivo y `CASH_OUT` negativo; ambos exigen motivo |
| RN-07-05 | La API recibe importes positivos y el dominio asigna el signo |
| RN-07-06 | Un egreso no puede dejar el efectivo esperado en negativo |
| RN-07-07 | Los asientos no se editan ni eliminan; un error se compensa con el movimiento inverso |
| RN-07-08 | El código y el nombre del medio de pago son únicos; un medio inactivo no recibe operaciones |
| RN-07-09 | `affects_cash_balance` no cambia en un medio ya usado |
| RN-07-10 | Al cerrar, el usuario informa lo contado y el sistema calcula esperado y diferencia |
| RN-07-11 | CASHIER y ADMIN pueden operar la caja (S-02, confirmado) |

El medio de pago se crea activo, con `code`, `name` y `affectsCashBalance` obligatorios; los textos se recortan y el código se guarda en mayúsculas. `PUT` reemplaza sus datos y estado (`code`, `name`, `affectsCashBalance`, `isActive`) con la versión leída: si cambió responde 409 `payment_methods.modified`; si no existe, 404 `payment_methods.not_found`; un código o un nombre repetido, 409 `payment_methods.code_taken` o `payment_methods.name_taken`. No se elimina. El listado incluye los inactivos, se pagina y se ordena por nombre. Guardar sin cambios no genera evento.

El bloqueo de `affectsCashBalance` (RN-07-09) se agrega con las tablas que lo condicionan: cobros en la spec 08 (hecho) y devoluciones en la 09. Cambiarlo en un medio usado responde 422 `payment_methods.balance_locked`; el resto de sus datos se puede editar.

La apertura recibe `openingAmount`, redondeado a dos decimales; fuera de rango responde 400. Con una sesión ya abierta responde 409 `cash.session_already_open`; si dos aperturas llegan a la vez, la que pierde recibe 409 `common.unique_violation`. `GET /cash-sessions/current` sin caja abierta responde 404 `cash.no_open_session`.

Un movimiento recibe `entryType` (`CASH_IN` o `CASH_OUT`), `amount` positivo, redondeado a dos decimales, y `description`, el motivo, recortado y de hasta 500 caracteres; datos inválidos responden 400. Sesión inexistente: 404 `cash.session_not_found`; cerrada: 409 `cash.session_closed`; egreso mayor que el efectivo esperado: 422 `cash.insufficient_cash`; ingreso que lo dejaría fuera de rango: 422 `cash.expected_cash_out_of_range`. Los asientos se listan paginados, del más reciente al más antiguo.

El cierre recibe `countedAmount`, 0 o más y redondeado a dos decimales (fuera de rango, 400), y devuelve la sesión con el arqueo; si ya estaba cerrada responde 409 `cash.session_closed`. El listado de sesiones se pagina, de la apertura más reciente a la más antigua; una sesión inexistente responde 404 `cash.session_not_found`.

### Efectivo esperado

```
apertura
+ cobros de la sesión con medios que afectan el efectivo      (spec 08)
− devoluciones de la sesión con medios que afectan el efectivo (spec 09)
+ suma firmada de CASH_IN y CASH_OUT de la sesión

diferencia = contado − esperado
```

`SALE`, `PRODUCT_VOID`, `COURTESY` y `REFUND` no participan: el efectivo sale de los cobros y devoluciones.

## Diseño

| Capa | Elementos |
|---|---|
| Domain | `PaymentMethod`, `CashRegisterSession`, `CashEntry`, cálculo de efectivo esperado |
| Application | Abrir, consultar, registrar movimiento, cerrar, gestionar medios de pago |
| Puertos | `ICashSessionRepository`, `ICashLedger`, `ICashFlowQuery`, `IPaymentMethodRepository` |
| Infrastructure | Bloqueo de la fila de sesión en toda escritura |

`ICashFlowQuery` entrega los totales que alimentan el cálculo. Aquí considera apertura y movimientos manuales; la spec 08 le suma los cobros y la 09, las devoluciones.

**Auditoría:** `cash.session_opened`, `cash.movement_recorded`, `cash.session_closed`, `cash.payment_method_changed` (alta, edición y desactivación).

## Persistencia

- `ux_cash_register_one_open_session` y restricciones de importes, diferencia y ciclo de vida según la referencia.
- `cash_register_entries` se crea con sus columnas propias; `ck_cash_entries_source_and_sign` cubre por ahora `CASH_IN` y `CASH_OUT`.
- Las columnas `sale_id`, `sale_adjustment_id`, `sale_refund_id` y sus ramas se agregan en las specs 08 y 09.
- Carga inicial idempotente: `CASH` (afecta efectivo), `DEBIT_CARD`, `CREDIT_CARD`, `BANK_TRANSFER`. Se hace al arrancar y solo si no hay ningún medio, para no recrear uno cuyo código se haya cambiado.

## API

| Método y ruta | Acceso |
|---|---|
| `GET /api/v1/payment-methods` | Autenticado |
| `POST /api/v1/payment-methods`, `PUT /api/v1/payment-methods/{id}` | ADMIN |
| `POST /api/v1/cash-sessions` (abrir) | ADMIN, CASHIER |
| `GET /api/v1/cash-sessions/current` | ADMIN, CASHIER |
| `GET /api/v1/cash-sessions`, `GET /api/v1/cash-sessions/{id}` | ADMIN |
| `POST /api/v1/cash-sessions/{id}/movements` | ADMIN, CASHIER |
| `GET /api/v1/cash-sessions/{id}/entries` | ADMIN, CASHIER |
| `POST /api/v1/cash-sessions/{id}/close` | ADMIN, CASHIER |

## Etapas

### Etapa 1: medios de pago

- [x] Dominio, migración, carga inicial y endpoints.

**Hecho cuando:** los medios iniciales existen sin duplicarse al reiniciar.

### Etapa 2: apertura de caja

- [x] Agregado, migración y consulta de la sesión actual.

**Hecho cuando:** abrir con una sesión ya abierta devuelve 409.

### Etapa 3: movimientos manuales

- [x] Libro de caja, migración, validación de efectivo disponible.

**Hecho cuando:** se rechazan un motivo vacío y un egreso mayor que el efectivo.

### Etapa 4: arqueo y cierre

- [x] Cálculo de efectivo esperado y cierre bajo bloqueo.
- [x] Listado y consulta de sesiones por identificador.

**Hecho cuando:** apertura 1000, ingreso 500, egreso 200 y contado 1250 dan esperado 1300 y diferencia −50.

## Criterios de aceptación

- Ningún asiento queda registrado en una sesión después de su cierre, aun con concurrencia.
