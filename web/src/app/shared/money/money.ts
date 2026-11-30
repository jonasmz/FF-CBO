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
