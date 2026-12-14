# SPEC-F12: Combos

**Depende de:** F03, F05, F06, F10 · **Backend:** [spec 10](../../specs/10-combos.md)
**Endpoints:** `/combos*`, `/sales/{id}/combos*`, `/public/*`

## Objetivo

Administrar combos y venderlos desde la sección de productos de la venta, con sus productos y su descuento cargados de un toque.

## Alcance

Incluye la gestión de combos, su venta y su impresión en el ticket.
La carta pública muestra los combos que se ofrecen (etapa 4).

## Pantallas

| Ruta | Contenido |
|---|---|
| `/catalog/combos` | Listado: nombre, productos, precio de lista, descuento, precio final, estado; crear, editar, activar y desactivar (ADMIN) |
| `/sales/{id}` | La sección de productos suma la categoría **Combos**; la cuenta muestra cada combo como un bloque |

## Reglas

| ID | Regla |
|---|---|
| RU-12-01 | El formulario del combo elige productos con su cantidad y muestra en vivo precio de lista, descuento y precio final |
| RU-12-02 | En la venta, **Combos** es la primera categoría si hay alguno ofrecido; cada tarjeta muestra el precio final y, tachado, el de lista. El buscador también encuentra combos |
| RU-12-03 | Tocar un combo suma uno al combo igual que ya esté en la cuenta; si no lo hay, lo agrega con cantidad 1 |
| RU-12-04 | En la cuenta, el combo es un bloque: nombre, cantidad, sus productos debajo, su descuento y su total. Se cambia la cantidad o se quita el bloque; sus productos no tienen acciones de edición |
| RU-12-05 | Tocar un producto suelto nunca lo suma a una línea de combo (amplía RU-05-05) |
| RU-12-06 | Con un combo en la cuenta, **Aplicar descuento** se deshabilita con su motivo; con un descuento aplicado, los combos se deshabilitan con su motivo |
| RU-12-07 | Anular, dar en cortesía o reintegrar sigue siendo por producto, también dentro del bloque (F06) |
| RU-12-08 | El ticket agrupa los productos bajo el nombre del combo y muestra su descuento (F10) |
| RU-12-09 | La carta pública muestra los combos ofrecidos arriba de todo, en un carrusel destacado, con sus productos, el precio final, tachado el de lista y lo que se ahorra. Se pueden sumar a "Mi pedido" |
| RU-12-10 | El combo admite una imagen propia opcional, que la carta usa en lugar de las de sus productos |

## Etapas

### Etapa 1: gestión de combos

- [ ] Listado, formulario y menú en Catálogo.

**Hecho cuando:** un ADMIN crea un combo y ve su precio final; un CASHIER no ve la gestión.

### Etapa 2: combos en la venta

- [ ] Categoría Combos, bloque en la cuenta, cantidad, quitar y exclusión con descuentos.

**Hecho cuando:** tocar dos veces un combo deja un bloque de cantidad 2 con el total esperado.

### Etapa 3: ticket

- [ ] Agrupación por combo en la vista previa y en la impresión.

**Hecho cuando:** el ticket de una venta con combo muestra el bloque y su descuento.

### Etapa 4: carta pública

- [ ] API pública con los combos ofrecidos y su sección en la carta. Actualiza la spec 10, que hoy los excluye.

**Hecho cuando:** un combo ofrecido se ve en la carta sin iniciar sesión, y uno inactivo o con un producto sin ofrecer, no.

## Criterios de aceptación

- Una venta de mesa con dos combos, un producto suelto y la anulación de un producto del combo se cobra, completa e imprime con los importes correctos.
