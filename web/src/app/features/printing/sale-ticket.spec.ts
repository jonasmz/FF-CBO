import { TICKET_WIDTH, encodePc858, renderTicket } from '@/app/core/printing/escpos';
import { Adjustment } from '@/app/features/reversals/adjustments-api';
import { Refund } from '@/app/features/reversals/refunds-api';
import { Sale } from '@/app/features/sales/sales-api';
import { SaleTicketData, saleTicketLines } from './sale-ticket';

const sale = {
    id: 123,
    saleType: 'TABLE',
    status: 'COMPLETED',
    tableId: 4,
    employeeId: 1,
    subtotalAmount: 13500,
    discountAmount: 1350,
    totalAmount: 12150,
    paidAmount: 10000,
    balanceAmount: 0,
    openedAt: '2026-12-04T00:10:00Z',
    completedAt: '2026-12-04T00:40:00Z',
    combos: [] as Sale['combos'],
    items: [
        { id: 1, menuItemId: 10, itemName: 'Hamburguesa completa con doble cheddar y panceta ahumada', quantity: 2, unitPrice: 6000, lineTotalAmount: 12000, notes: 'sin cebolla', saleComboId: null },
        { id: 2, menuItemId: 11, itemName: 'Gaseosa lata', quantity: 1, unitPrice: 1500, lineTotalAmount: 1500, notes: null, saleComboId: null }
    ],
    discounts: [{ discountId: 1, name: 'Happy hour', appliedAmount: 1350 }],
    payments: [
        { id: 1, paymentMethodId: 1, amount: 6000, reference: null, paidAt: '2026-12-04T00:35:00Z' },
        { id: 2, paymentMethodId: 1, amount: 4000, reference: null, paidAt: '2026-12-04T00:36:00Z' }
    ]
} as Sale;

const adjustment = (id: number, values: Partial<Adjustment>) => ({ id, saleId: 123, saleItemId: null, quantity: null, restock: false, reason: 'x', createdByUserId: 1, createdAt: '', ...values }) as Adjustment;

const data: SaleTicketData = {
    restaurant: { name: 'Buena Onda', address: 'Av. Siempre Viva 742', phone: null },
    currencyCode: 'ARS',
    timeZone: 'America/Argentina/Buenos_Aires',
    sale,
    adjustments: [
        adjustment(1, { adjustmentType: 'PRODUCT_VOID', saleItemId: 2, quantity: 1, amount: 1500, status: 'CONFIRMED' }),
        adjustment(2, { adjustmentType: 'COURTESY', amount: 650, status: 'CONFIRMED' }),
        adjustment(3, { adjustmentType: 'COURTESY', amount: 999, status: 'PENDING' })
    ],
    refunds: [
        { id: 1, status: 'CONFIRMED', payments: [{ id: 1, paymentMethodId: 1, amount: 2000, reference: null, refundedAt: '' }] } as unknown as Refund,
        { id: 2, status: 'CANCELLED', payments: [] } as unknown as Refund
    ],
    paymentMethods: [{ id: 1, name: 'Efectivo' }] as unknown as SaleTicketData['paymentMethods'],
    tableNumber: 4,
    employeeName: 'Juan Pérez',
    printedAt: '2026-12-04T00:45:00Z'
};

describe('ticket de venta', () => {
    const lines = saleTicketLines(data).map((line) => line.text);

    it('no supera el ancho y alinea los importes a la derecha', () => {
        expect(lines.every((line) => line.length <= TICKET_WIDTH)).toBe(true);
        expect(lines).toContain('Subtotal' + ' '.repeat(TICKET_WIDTH - 8 - 9) + '13.500,00');
    });

    it('corta los nombres largos sin partir palabras y pone el importe en la última línea', () => {
        const first = lines.findIndex((line) => line.startsWith('2 x Hamburguesa'));

        expect(lines[first].trimEnd().endsWith('panceta')).toBe(false);
        expect(lines[first + 1]).toMatch(/ahumada +12\.000,00$/);
        expect(lines[first + 2]).toBe('    (sin cebolla)');
    });

    it('muestra lo confirmado en negativo y omite lo pendiente o cancelado', () => {
        expect(lines).toContain(row('Descuento Happy hour', '-1.350,00'));
        expect(lines).toContain(row('Anulación 1 x Gaseosa lata', '-1.500,00'));
        expect(lines).toContain(row('Cortesía de la venta', '-650,00'));
        expect(lines).toContain(row('TOTAL A PAGAR ARS', '10.000,00'));
        expect(lines).toContain(row('Efectivo', '10.000,00'));
        expect(lines).toContain(row('Reintegro (Efectivo)', '-2.000,00'));
        expect(lines.some((line) => line.includes('999'))).toBe(false);
        expect(lines.some((line) => line.startsWith('Saldo pendiente'))).toBe(false);
    });

    it('agrupa los productos de un combo y muestra su descuento', () => {
        const withCombo: Sale = {
            ...sale,
            discountAmount: 1200,
            discounts: [],
            combos: [{ saleComboId: 7, comboId: 1, name: 'Combo simple', quantity: 2, listAmount: 12000, discountAmount: 1200, totalAmount: 10800 }],
            items: [{ ...sale.items[0], notes: null, saleComboId: 7 }, sale.items[1]]
        };
        const lines = saleTicketLines({ ...data, sale: withCombo }).map((line) => line.text);
        const header = lines.indexOf('2 x Combo simple');
        const discount = lines.findIndex((line) => /^  Descuento del combo +-1\.200,00$/.test(line));

        expect(lines[header + 1].startsWith('  2 x Hamburguesa')).toBe(true);
        expect(discount).toBeGreaterThan(header);
        expect(lines[discount + 1]).toBe(row('1 x Gaseosa lata', '1.500,00'));
        expect(lines).toContain(row('Descuentos de combos', '-1.200,00'));
        expect(lines.every((line) => line.length <= TICKET_WIDTH)).toBe(true);
    });

    it('lleva la fecha de completada en la zona del restaurante y la leyenda', () => {
        expect(lines).toContain(row('Venta N° 123', '03/12/2026 21:40:00'));
        expect(lines).toContain('Mesa 4 · Atendió: Juan Pérez');
        expect(lines).toContain('NO VÁLIDO COMO FACTURA');
    });

    it('codifica los acentos en PC858 y abre el cajón solo si se pide', () => {
        expect(encodePc858('áéíóú ñÑ ¿¡ ã')).toEqual([0xa0, 0x82, 0xa1, 0xa2, 0xa3, 0x20, 0xa4, 0xa5, 0x20, 0xa8, 0xad, 0x20, 0x61]);

        const drawer = [0x1b, 0x70, 0x00];
        const includes = (bytes: Uint8Array) => Array.from(bytes).join(',').includes(drawer.join(','));

        expect(includes(renderTicket([{ text: 'x' }], { openDrawer: true }))).toBe(true);
        expect(includes(renderTicket([{ text: 'x' }]))).toBe(false);
    });
});

function row(label: string, value: string): string {
    return label + ' '.repeat(TICKET_WIDTH - label.length - value.length) + value;
}
