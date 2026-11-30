import { Injectable, inject } from '@angular/core';
import { ConfirmationService } from '@openng/optimus-ui/api';

export interface ConfirmRequest {
    header: string;
    /** Debe nombrar el importe o el objeto afectado (RU-G-11). */
    message: string;
    acceptLabel: string;
    danger?: boolean;
}

/** Diálogo de confirmación de las acciones irreversibles. */
@Injectable({ providedIn: 'root' })
export class Confirm {
    private readonly confirmations = inject(ConfirmationService);

    /** `true` si se acepta; `false` si se rechaza o se cierra el diálogo. */
    ask(request: ConfirmRequest): Promise<boolean> {
        return new Promise((resolve) => {
            this.confirmations.confirm({
                header: request.header,
                message: request.message,
                icon: 'pi pi-exclamation-triangle',
                acceptButtonProps: { label: request.acceptLabel, severity: request.danger ? 'danger' : 'primary' },
                rejectButtonProps: { label: 'Volver', severity: 'secondary', outlined: true },
                accept: () => resolve(true),
                reject: () => resolve(false)
            });
        });
    }
}
