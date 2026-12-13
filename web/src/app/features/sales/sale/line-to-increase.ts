import { Adjustment } from '@/app/features/reversals/adjustments-api';
import { MenuItem } from '@/app/features/catalog/menu-items/menu-items-api';
import { SaleItem } from '../sales-api';

/**
 * La línea a la que sumar una unidad al tocar un producto (RU-05-05): la más reciente de ese producto que tenga su
 * precio vigente, fuera de un combo, sin observaciones y sin anulaciones ni cortesías pendientes o confirmadas.
 */
export function lineToIncrease(items: readonly SaleItem[], adjustments: readonly Adjustment[], product: MenuItem): SaleItem | undefined {
    const adjusted = new Set(adjustments.filter((adjustment) => adjustment.status !== 'CANCELLED').map((adjustment) => adjustment.saleItemId));

    return items.filter((item) => item.saleComboId === null && item.menuItemId === product.id && item.unitPrice === product.price && !item.notes && !adjusted.has(item.id)).at(-1);
}
