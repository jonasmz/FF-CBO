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
| RN-07-11 | CASHIER y ADMIN pueden operar la caja (S-02) |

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

`ICashFlowQuery` entrega los totales que alimentan el cálculo. Aquí considera apertura y movimientos manuales; las specs 08 y 09 le suman cobros y devoluciones.

**Auditoría:** `cash.session_opened`, `cash.movement_recorded`, `cash.session_closed`, `cash.payment_method_changed`.

## Persistencia

- `ux_cash_register_one_open_session` y restricciones de importes, diferencia y ciclo de vida según la referencia.
- `cash_register_entries` se crea con sus columnas propias; `ck_cash_entries_source_and_sign` cubre por ahora `CASH_IN` y `CASH_OUT`.
- Las columnas `sale_id`, `sale_adjustment_id`, `sale_refund_id` y sus ramas se agregan en las specs 08 y 09.
- Carga inicial idempotente: `CASH` (afecta efectivo), `DEBIT_CARD`, `CREDIT_CARD`, `BANK_TRANSFER`.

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

- [ ] Dominio, migración, carga inicial y endpoints.

**Hecho cuando:** los medios iniciales existen sin duplicarse al reiniciar.

### Etapa 2: apertura de caja

- [ ] Agregado, migración y consulta de la sesión actual.

**Hecho cuando:** dos aperturas simultáneas dejan una sola sesión y la otra recibe 409.

### Etapa 3: movimientos manuales

- [ ] Libro de caja, migración, validación de efectivo disponible.

**Hecho cuando:** se rechazan un motivo vacío y un egreso mayor que el efectivo.

### Etapa 4: arqueo y cierre

- [ ] Cálculo de efectivo esperado y cierre bajo bloqueo.

**Hecho cuando:** apertura 1000, ingreso 500, egreso 200 y contado 1250 dan esperado 1300 y diferencia −50.

## Criterios de aceptación

- Ningún asiento queda registrado en una sesión después de su cierre, aun con concurrencia.
