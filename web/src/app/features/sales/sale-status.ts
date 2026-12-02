import { SaleStatus, SaleSummary } from './sales-api';

/** Cómo se muestra cada estado de una venta. */
export const SALE_STATUSES: Record<SaleStatus, { label: string; severity: 'info' | 'success' | 'secondary' }> = {
    OPEN: { label: 'Abierta', severity: 'info' },
    COMPLETED: { label: 'Completada', severity: 'success' },
    CANCELLED: { label: 'Cancelada', severity: 'secondary' }
};

/** Completada sin cobrarse por entero: queda plata por cobrar (RU-05-16). */
export function hasDebt(sale: Pick<SaleSummary, 'status' | 'balanceAmount'>): boolean {
    return sale.status === 'COMPLETED' && sale.balanceAmount > 0;
}
