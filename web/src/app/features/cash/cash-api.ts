import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { Page, PageRequest } from '@/app/core/api/page';
import { CashSession } from '@/app/core/cash/cash-session';

/** Los movimientos manuales; los demás asientos los genera la operación. */
export type CashMovementType = 'CASH_IN' | 'CASH_OUT';

export type CashEntryType = CashMovementType | 'SALE' | 'PRODUCT_VOID' | 'COURTESY' | 'REFUND';

/** Asiento de caja; `amount` es negativo cuando resta. Solo los movimientos manuales tienen motivo. */
export interface CashEntry {
    id: number;
    cashRegisterSessionId: number;
    entryType: CashEntryType;
    amount: number;
    description: string | null;
    saleId: number | null;
    saleAdjustmentId: number | null;
    saleRefundId: number | null;
    recordedByUserId: number;
    occurredAt: string;
}

/** Cobros y devoluciones por un medio de pago; `netAmount` es su diferencia. */
export interface PaymentMethodTotals {
    paymentMethodId: number;
    code: string;
    name: string;
    affectsCashBalance: boolean;
    paymentsAmount: number;
    refundsAmount: number;
    netAmount: number;
}

/** Arqueo completo de una sesión, abierta o cerrada. */
export interface CashSessionSummary {
    session: CashSession;
    /** Solo los medios con actividad en la sesión. */
    paymentMethods: PaymentMethodTotals[];
    /** `cashOutAmount` es negativo o cero. */
    manualMovements: { cashInAmount: number; cashOutAmount: number; netAmount: number };
    /** Solo con los medios que afectan el efectivo; `refundsAmount` es positivo y resta. */
    cash: { openingAmount: number; paymentsAmount: number; refundsAmount: number; manualNetAmount: number; expectedAmount: number };
    /** Según los asientos de la sesión; anulaciones, cortesías y reintegros son negativos o cero. */
    salesResult: { salesAmount: number; productVoidsAmount: number; courtesiesAmount: number; refundsAmount: number; netAmount: number };
}

/** `amount` siempre es positivo: el tipo define si suma o resta. */
export interface CashMovement {
    entryType: CashMovementType;
    amount: number;
    description: string;
}

/** La sesión cambió desde que se leyó: ya no admite operaciones. */
export const SESSION_GONE_CODES = ['cash.session_closed', 'cash.session_not_found'];

@Injectable({ providedIn: 'root' })
export class CashApi {
    private readonly api = inject(ApiClient);

    open(openingAmount: number): Observable<CashSession> {
        return this.api.post<CashSession>('/cash-sessions', { openingAmount });
    }

    /** Solo ADMIN. De la apertura más reciente a la más antigua. */
    sessions(request: PageRequest): Observable<Page<CashSession>> {
        return this.api.getPage<CashSession>('/cash-sessions', request);
    }

    /** Solo ADMIN. */
    summary(sessionId: number): Observable<CashSessionSummary> {
        return this.api.get<CashSessionSummary>(`/cash-sessions/${sessionId}/summary`);
    }

    /** Asientos de la sesión, del más reciente al más antiguo. */
    entries(sessionId: number, request: PageRequest): Observable<Page<CashEntry>> {
        return this.api.getPage<CashEntry>(`/cash-sessions/${sessionId}/entries`, request);
    }

    recordMovement(sessionId: number, movement: CashMovement): Observable<CashEntry> {
        return this.api.post<CashEntry>(`/cash-sessions/${sessionId}/movements`, movement);
    }

    /** Devuelve la sesión cerrada, con lo esperado, lo contado y la diferencia. */
    close(sessionId: number, countedAmount: number): Observable<CashSession> {
        return this.api.post<CashSession>(`/cash-sessions/${sessionId}/close`, { countedAmount });
    }
}
