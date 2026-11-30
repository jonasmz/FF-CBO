import { SessionUser } from '@/app/core/auth/session';
import { formatQuantity } from '@/app/shared/format/format';
import { Adjustment, AdjustmentType, ReversalStatus } from './adjustments-api';

export const ADJUSTMENT_TYPES: Record<AdjustmentType, string> = { PRODUCT_VOID: 'Anulación', COURTESY: 'Cortesía' };

/** Cómo se muestra cada estado de una solicitud. */
export const REVERSAL_STATUSES: Record<ReversalStatus, { label: string; severity: 'warn' | 'success' | 'secondary' }> = {
    PENDING: { label: 'Pendiente', severity: 'warn' },
    CONFIRMED: { label: 'Confirmada', severity: 'success' },
    CANCELLED: { label: 'Cancelada', severity: 'secondary' }
};

/** Lo que corrige un ajuste, con las líneas de su venta para nombrar el producto. */
export function adjustmentTarget(adjustment: Adjustment, items: readonly { id: number; itemName: string }[]): string {
    if (adjustment.saleItemId === null) {
        return 'Venta completa';
    }

    const name = items.find((item) => item.id === adjustment.saleItemId)?.itemName ?? `Línea #${adjustment.saleItemId}`;

    return `${formatQuantity(adjustment.quantity)} × ${name}`;
}

/** Pendiente, y de ADMIN o de quien la solicitó (RU-06-07). */
export function canCancel(request: { status: ReversalStatus; createdByUserId: number }, user: SessionUser | null): boolean {
    return request.status === 'PENDING' && (user?.role === 'ADMIN' || user?.userId === request.createdByUserId);
}
