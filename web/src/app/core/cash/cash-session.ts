export type CashSessionStatus = 'OPEN' | 'CLOSED';

/** Sesión de caja, como la devuelve `/cash-sessions`. Los datos del cierre son nulos mientras está abierta. */
export interface CashSession {
    id: number;
    status: CashSessionStatus;
    openingAmount: number;
    openedByUserId: number;
    openedAt: string;
    closedByUserId: number | null;
    closedAt: string | null;
    expectedClosingAmount: number | null;
    countedClosingAmount: number | null;
    differenceAmount: number | null;
}
