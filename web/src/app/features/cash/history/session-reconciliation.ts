import { sumAmounts } from '@/app/shared/money/money';
import { CashSessionSummary } from '../cash-api';

/**
 * Cuánto se cobró en la sesión (cobros menos devoluciones, de todos los medios) y cuánto le falta o le sobra al
 * resultado de ventas para igualarlo (RU-04-08). Positivo: ventas que no se cobraron en esta caja.
 */
export function reconcileSession(summary: Pick<CashSessionSummary, 'paymentMethods' | 'salesResult'>): { collected: number; difference: number } {
    const collected = sumAmounts(summary.paymentMethods.map((method) => method.netAmount));

    return { collected, difference: sumAmounts([summary.salesResult.netAmount, -collected]) };
}
