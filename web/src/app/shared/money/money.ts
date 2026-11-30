/** Cálculos de ayuda con dinero, en centavos enteros (RU-G-03). Nunca reemplazan la validación de la API. */

function toCents(amount: number): number {
    return Math.round(amount * 100);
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
