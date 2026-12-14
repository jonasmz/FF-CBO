/** Cálculos de ayuda con dinero, en centavos enteros (RU-G-03). Nunca reemplazan la validación de la API. */

function toCents(amount: number): number {
    return Math.round(amount * 100);
}

/** Suma de importes, para totalizar lo que la API devuelve por separado. */
export function sumAmounts(amounts: readonly number[]): number {
    return amounts.reduce((cents, amount) => cents + toCents(amount), 0) / 100;
}

/** Vuelto de lo que se paga respecto del importe aplicado, o `null` si no alcanza (RU-05-08). */
export function changeDue(tendered: number, amount: number): number | null {
    const cents = toCents(tendered) - toCents(amount);

    return cents < 0 ? null : cents / 100;
}

/** Saldo que quedaría tras cobrar el importe, o `null` si lo supera. */
export function balanceAfter(balance: number, amount: number): number | null {
    const cents = toCents(balance) - toCents(amount);

    return cents < 0 ? null : cents / 100;
}

/**
 * Importe unitario máximo a reintegrar: el precio de la línea neto de descuentos,
 * `precio × total / subtotal`, a dos decimales (RU-06-06).
 */
export function maxRefundUnit(unitPrice: number, total: number, subtotal: number): number {
    // En `BigInt`: el producto de los centavos puede superar los enteros exactos de `number`.
    const [price, net, gross] = [unitPrice, total, subtotal].map((amount) => BigInt(toCents(amount)));

    // Redondeo mitad hacia arriba, como la API.
    return Number((2n * price * net + gross) / (2n * gross)) / 100;
}

/** Lo que falta repartir de un total entre varios importes; negativo si sobra (RU-06-08). */
export function unassignedAmount(total: number, amounts: readonly (number | null)[]): number {
    return amounts.reduce<number>((cents, amount) => cents - toCents(amount ?? 0), toCents(total)) / 100;
}

/** Total de una línea de compra en centavos: cantidad y precio, de hasta cuatro decimales. */
function lineCents(quantity: number, unitPrice: number): bigint {
    // En `BigInt`, en diezmilésimas: el producto puede superar los enteros exactos de `number`.
    const [units, price] = [quantity, unitPrice].map((value) => BigInt(Math.round(value * 10000)));

    // Redondeo mitad hacia arriba, como la API.
    return (units * price + 500000n) / 1000000n;
}

/** Vista previa del total de una línea de compra, o `null` si falta un dato (RU-07-06). */
export function purchaseLineTotal(quantity: number | null, unitPrice: number | null): number | null {
    return quantity === null || unitPrice === null ? null : Number(lineCents(quantity, unitPrice)) / 100;
}

/** Vista previa del total de una orden: la suma de las líneas completas, cada una ya redondeada. */
export function purchaseOrderTotal(lines: readonly { quantity: number | null; unitPrice: number | null }[]): number {
    const cents = lines.reduce((sum, { quantity, unitPrice }) => (quantity === null || unitPrice === null ? sum : sum + lineCents(quantity, unitPrice)), 0n);

    return Number(cents) / 100;
}

/**
 * Vista previa del precio de un combo (RU-12-01), o `null` si falta un producto o una cantidad. Cada producto se
 * redondea como una línea de venta y el porcentaje, sobre la suma, como hace la API.
 */
export function comboPrice(
    lines: readonly { unitPrice: number | null; quantity: number | null }[],
    discountType: 'PERCENTAGE' | 'FIXED_AMOUNT',
    discountValue: number | null
): { listPrice: number; discountAmount: number | null; finalPrice: number | null } | null {
    if (lines.length === 0) {
        return null;
    }

    let list = 0n;

    for (const { unitPrice, quantity } of lines) {
        if (unitPrice === null || quantity === null) {
            return null;
        }

        // En `BigInt`: centavos por milésimas puede superar los enteros exactos de `number`.
        list += (BigInt(toCents(unitPrice)) * BigInt(Math.round(quantity * 1000)) + 500n) / 1000n;
    }

    const listPrice = Number(list) / 100;

    if (discountValue === null) {
        return { listPrice, discountAmount: null, finalPrice: null };
    }

    // El porcentaje, con dos decimales, queda en centésimas.
    const discount = discountType === 'PERCENTAGE' ? (list * BigInt(Math.round(discountValue * 100)) + 5000n) / 10000n : BigInt(toCents(discountValue));

    return { listPrice, discountAmount: Number(discount) / 100, finalPrice: Number(list - discount) / 100 };
}
