import { SessionUser } from '@/app/core/auth/session';
import { formatQuantity } from '@/app/shared/format/format';
import { Adjustment, AdjustmentType, ReversalStatus } from './adjustments-api';
import { Refund } from './refunds-api';

export const ADJUSTMENT_TYPES: Record<AdjustmentType, string> = { PRODUCT_VOID: 'Anulación', COURTESY: 'Cortesía' };

/** Cómo se muestra cada estado de una solicitud. */
export const REVERSAL_STATUSES: Record<ReversalStatus, { label: string; severity: 'warn' | 'success' | 'secondary' }> = {
    PENDING: { label: 'Pendiente', severity: 'warn' },
    CONFIRMED: { label: 'Confirmada', severity: 'success' },
    CANCELLED: { label: 'Cancelada', severity: 'secondary' }
};

/** Lo que corrige un ajuste, con las líneas de su venta para nombrar el producto. */
export function adjustmentTarget(adjustment: Adjustment, items: readonly { id: number; itemName: string }[]): string {
    return adjustment.saleItemId === null ? 'Venta completa' : lineTarget(adjustment.saleItemId, adjustment.quantity!, items);
}

/** Las líneas que devuelve un reintegro. */
export function refundTarget(refund: Refund, items: readonly { id: number; itemName: string }[]): string {
    return refund.items.map((line) => lineTarget(line.saleItemId, line.quantity, items)).join(', ');
}

function lineTarget(saleItemId: number, quantity: number, items: readonly { id: number; itemName: string }[]): string {
    const name = items.find((item) => item.id === saleItemId)?.itemName ?? `Línea #${saleItemId}`;

    return `${formatQuantity(quantity)} × ${name}`;
}

/** Pendiente, y de ADMIN o de quien la solicitó (RU-06-07). */
export function canCancel(request: { status: ReversalStatus; createdByUserId: number }, user: SessionUser | null): boolean {
    return request.status === 'PENDING' && (user?.role === 'ADMIN' || user?.userId === request.createdByUserId);
}
