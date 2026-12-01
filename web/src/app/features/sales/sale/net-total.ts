import { sumAmounts } from '@/app/shared/money/money';
import { Sale } from '../sales-api';

/**
 * El total neto de la venta y lo que le restan las anulaciones y cortesías confirmadas, o `null` si no restan nada
 * (RU-06-12). Sale de los importes de la API, donde el saldo es el total menos esos ajustes y lo cobrado.
 */
export function netTotal(sale: Sale): { net: number; adjusted: number } | null {
    const net = sumAmounts([sale.paidAmount, sale.balanceAmount]);
    const adjusted = sumAmounts([sale.totalAmount, -net]);

    return adjusted > 0 ? { net, adjusted } : null;
}
