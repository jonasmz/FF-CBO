import { Combo } from '@/app/features/catalog/combos/combos-api';
import { Adjustment } from '@/app/features/reversals/adjustments-api';
import { comboPrice } from '@/app/shared/money/money';
import { Sale, SaleCombo } from '../sales-api';

/**
 * El combo de la venta al que sumar uno al tocar un combo (RU-12-03): el más reciente igual al vigente (mismos
 * productos, cantidades, precios y descuento) y sin anulaciones ni cortesías pendientes o confirmadas.
 */
export function comboToIncrease(sale: Sale, adjustments: readonly Adjustment[], combo: Combo): SaleCombo | undefined {
    const adjusted = new Set(adjustments.filter((adjustment) => adjustment.status !== 'CANCELLED').map((adjustment) => adjustment.saleItemId));

    return sale.combos
        .filter((added) => {
            const lines = sale.items.filter((item) => item.saleComboId === added.saleComboId);
            const sameLines =
                added.comboId === combo.id &&
                lines.length === combo.items.length &&
                combo.items.every((product) =>
                    lines.some(
                        (line) =>
                            line.menuItemId === product.menuItemId && line.unitPrice === product.unitPrice && Math.round(line.quantity * 1000) === Math.round(product.quantity * 1000) * added.quantity && !adjusted.has(line.id)
                    )
                );

            if (!sameLines) {
                return false;
            }

            const value = combo.discountType === 'PERCENTAGE' ? combo.discountValue : Math.round(combo.discountValue * 100 * added.quantity) / 100;

            return comboPrice(lines, combo.discountType, value)?.discountAmount === added.discountAmount;
        })
        .at(-1);
}
