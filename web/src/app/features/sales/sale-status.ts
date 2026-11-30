import { SaleStatus } from './sales-api';

/** Cómo se muestra cada estado de una venta. */
export const SALE_STATUSES: Record<SaleStatus, { label: string; severity: 'info' | 'success' | 'secondary' }> = {
    OPEN: { label: 'Abierta', severity: 'info' },
    COMPLETED: { label: 'Completada', severity: 'success' },
    CANCELLED: { label: 'Cancelada', severity: 'secondary' }
};
