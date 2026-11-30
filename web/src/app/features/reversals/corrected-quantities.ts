import { Adjustment } from './adjustments-api';
import { Refund } from './refunds-api';

/** Cantidades de una línea ya corregidas, en milésimas para sumar sin error de coma flotante. */
export interface CorrectedLine {
    voided: number;
    courtesy: number;
    refunded: number;
}

/** Lo anulado, bonificado y reintegrado de cada línea, según lo confirmado (RU-06-05). */
export function correctedQuantities(adjustments: readonly Adjustment[], refunds: readonly Refund[]): Map<number, CorrectedLine> {
    const lines = new Map<number, CorrectedLine>();
    const add = (id: number, kind: keyof CorrectedLine, quantity: number) => {
        const line = lines.get(id) ?? { voided: 0, courtesy: 0, refunded: 0 };

        line[kind] += Math.round(quantity * 1000);
        lines.set(id, line);
    };

    for (const { saleItemId, status, adjustmentType, quantity } of adjustments) {
        if (status === 'CONFIRMED' && saleItemId !== null) {
            add(saleItemId, adjustmentType === 'PRODUCT_VOID' ? 'voided' : 'courtesy', quantity!);
        }
    }

    for (const refund of refunds) {
        if (refund.status === 'CONFIRMED') {
            for (const item of refund.items) {
                add(item.saleItemId, 'refunded', item.quantity);
            }
        }
    }

    return lines;
}
