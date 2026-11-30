import { AdjustmentType, ReversalStatus } from './adjustments-api';

export const ADJUSTMENT_TYPES: Record<AdjustmentType, string> = { PRODUCT_VOID: 'Anulación', COURTESY: 'Cortesía' };

/** Cómo se muestra cada estado de una solicitud. */
export const REVERSAL_STATUSES: Record<ReversalStatus, { label: string; severity: 'warn' | 'success' | 'secondary' }> = {
    PENDING: { label: 'Pendiente', severity: 'warn' },
    CONFIRMED: { label: 'Confirmada', severity: 'success' },
    CANCELLED: { label: 'Cancelada', severity: 'secondary' }
};
