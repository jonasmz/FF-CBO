import { TICKET_WIDTH, TicketLine, columns, rule, wrap } from '@/app/core/printing/escpos';
import { PaymentMethod } from '@/app/features/catalog/payment-methods/payment-methods-api';
import { Adjustment } from '@/app/features/reversals/adjustments-api';
import { Refund } from '@/app/features/reversals/refunds-api';
import { Sale, SaleItem } from '@/app/features/sales/sales-api';
import { formatDateTime, formatQuantity } from '@/app/shared/format/format';

/** Todo lo que lleva el ticket de una venta (SPEC-F10). */
export interface SaleTicketData {
    restaurant: { name: string; address: string | null; phone: string | null };
    currencyCode: string;
    timeZone: string;
    sale: Sale;
    /** De cualquier estado: el ticket toma solo los confirmados (RU-10-05). */
    adjustments: readonly Adjustment[];
    refunds: readonly Refund[];
    paymentMethods: readonly PaymentMethod[];
    tableNumber: number | null;
    employeeName: string | null;
    /** Instante ISO 8601 de la impresión. */
    printedAt: string;
}

const AMOUNT = new Intl.NumberFormat('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

/** Importe sin símbolo; el código de moneda va junto al total. */
function amount(value: number): string {
    // Evita "-0,00".
    return AMOUNT.format(Math.abs(value) < 0.005 ? 0 : value);
}

function text(value: string, style: Omit<TicketLine, 'text'> = {}): TicketLine[] {
    return wrap(value).map((line) => ({ text: line, ...style }));
}

function row(label: string, value: number, style: Omit<TicketLine, 'text'> = {}): TicketLine[] {
    return columns(label, amount(value)).map((line) => ({ text: line, ...style }));
}

/** Líneas del ticket de una venta completada, listas para {@link renderTicket}. */
export function saleTicketLines(data: SaleTicketData): TicketLine[] {
    const { restaurant, sale, timeZone } = data;
    const items = new Map(sale.items.map((item) => [item.id, item]));
    const methodName = (id: number) => data.paymentMethods.find((method) => method.id === id)?.name ?? `Medio ${id}`;
    const adjustments = data.adjustments.filter((adjustment) => adjustment.status === 'CONFIRMED');
    const refunds = data.refunds.filter((refund) => refund.status === 'CONFIRMED');
    const lines: TicketLine[] = [];
    const divider = () => lines.push({ text: rule() });

    lines.push(...text(restaurant.name.toUpperCase(), { align: 'center', bold: true, tall: true }));

    for (const detail of [restaurant.address, restaurant.phone && `Tel. ${restaurant.phone}`]) {
        if (detail) {
            lines.push(...text(detail, { align: 'center' }));
        }
    }

    divider();
    lines.push(...columns(`Venta N° ${sale.id}`, formatDateTime(sale.completedAt ?? sale.openedAt, timeZone)).map((line) => ({ text: line })));
    const place = data.tableNumber !== null ? `Mesa ${data.tableNumber}` : 'Venta directa';
    lines.push(...text(data.employeeName ? `${place} · Atendió: ${data.employeeName}` : place));
    divider();

    // Primero cada combo con sus productos y su descuento, después las líneas sueltas (RU-12-08).
    const itemLines = (item: SaleItem, indent: string) => {
        lines.push(...columns(`${formatQuantity(item.quantity)} x ${item.itemName}`, amount(item.lineTotalAmount), TICKET_WIDTH - indent.length).map((line) => ({ text: indent + line })));

        if (item.notes) {
            lines.push(...wrap(`(${item.notes})`, TICKET_WIDTH - indent.length - 4).map((note) => ({ text: `${indent}    ${note}` })));
        }
    };

    for (const combo of sale.combos) {
        lines.push(...text(`${formatQuantity(combo.quantity)} x ${combo.name}`, { bold: true }));
        sale.items.filter((item) => item.saleComboId === combo.saleComboId).forEach((item) => itemLines(item, '  '));
        lines.push(...columns('Descuento del combo', amount(-combo.discountAmount), TICKET_WIDTH - 2).map((line) => ({ text: `  ${line}` })));
    }

    sale.items.filter((item) => item.saleComboId === null).forEach((item) => itemLines(item, ''));

    divider();
    lines.push(...row('Subtotal', sale.subtotalAmount));

    // Con combos no hay otros descuentos: la suma de los suyos es el descuento de la venta.
    if (sale.combos.length > 0) {
        lines.push(...row('Descuentos de combos', -sale.discountAmount));
    }

    for (const discount of sale.discounts) {
        lines.push(...row(`Descuento ${discount.name}`, -discount.appliedAmount));
    }

    lines.push(...row(`TOTAL ${data.currencyCode}`, sale.totalAmount, { bold: true, tall: true }));

    if (adjustments.length > 0) {
        for (const adjustment of adjustments) {
            const kind = adjustment.adjustmentType === 'PRODUCT_VOID' ? 'Anulación' : 'Cortesía';
            const item = adjustment.saleItemId !== null ? items.get(adjustment.saleItemId) : undefined;
            const label = item ? `${kind} ${formatQuantity(adjustment.quantity)} x ${item.itemName}` : `${kind} de la venta`;

            lines.push(...row(label, -adjustment.amount));
        }

        const adjusted = adjustments.reduce((total, adjustment) => total - adjustment.amount, sale.totalAmount);
        lines.push(...row(`TOTAL A PAGAR ${data.currencyCode}`, adjusted, { bold: true }));
    }

    divider();

    // Un renglón por medio, en el orden del primer cobro.
    const paid = new Map<number, number>();

    for (const payment of sale.payments) {
        paid.set(payment.paymentMethodId, (paid.get(payment.paymentMethodId) ?? 0) + payment.amount);
    }

    for (const [methodId, total] of paid) {
        lines.push(...row(methodName(methodId), total));
    }

    for (const refund of refunds) {
        for (const payment of refund.payments) {
            lines.push(...row(`Reintegro (${methodName(payment.paymentMethodId)})`, -payment.amount));
        }
    }

    if (Math.abs(sale.balanceAmount) >= 0.005) {
        lines.push(...row('Saldo pendiente', sale.balanceAmount, { bold: true }));
    }

    divider();
    lines.push({ text: 'NO VÁLIDO COMO FACTURA', align: 'center', bold: true });
    lines.push({ text: `Impreso ${formatDateTime(data.printedAt, timeZone)}`, align: 'center' });

    return lines;
}

