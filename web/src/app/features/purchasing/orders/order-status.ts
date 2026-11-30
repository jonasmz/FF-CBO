import { PurchaseOrderStatus, PurchaseOrderSummary } from './purchase-orders-api';

/** Cómo se muestra cada estado de una orden de compra. */
export const PURCHASE_ORDER_STATUSES: Record<PurchaseOrderStatus, { label: string; severity: 'info' | 'warn' | 'success' | 'secondary' }> = {
    DRAFT: { label: 'Borrador', severity: 'info' },
    ORDERED: { label: 'Pedida', severity: 'warn' },
    RECEIVED: { label: 'Recibida', severity: 'success' },
    CANCELLED: { label: 'Cancelada', severity: 'secondary' }
};

/** El número es opcional: sin él, la orden se nombra por su identificador. */
export function orderName(order: Pick<PurchaseOrderSummary, 'id' | 'orderNumber'>): string {
    return order.orderNumber ?? `Orden #${order.id}`;
}
