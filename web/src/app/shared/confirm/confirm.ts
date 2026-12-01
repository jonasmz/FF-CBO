import { Injectable, inject } from '@angular/core';
import { Confirmation, ConfirmationService } from '@openng/optimus-ui/api';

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
        const opener = document.activeElement as HTMLElement | null;

        return new Promise<boolean>((resolve) => {
            const confirmation: Confirmation = {
                header: request.header,
                message: request.message,
                icon: 'pi pi-exclamation-triangle',
                acceptButtonProps: { label: request.acceptLabel, severity: request.danger ? 'danger' : 'primary' },
                rejectButtonProps: { label: 'Volver', severity: 'secondary', outlined: true },
                accept: () => answer(true),
                reject: () => answer(false)
            };
            // Corrige un defecto de Optimus UI 2.0.0: al cerrarse, el diálogo da de baja estos eventos, pero un segundo
            // toque, con él todavía en pantalla, intenta emitirlos y falla. Una vez respondido, se quitan.
            const answer = (accepted: boolean) => {
                confirmation.acceptEvent = confirmation.rejectEvent = undefined;
                resolve(accepted);
            };

            this.confirmations.confirm(confirmation);
        }).then((accepted) => {
            // Al rechazar, el foco vuelve a la acción; se espera a que quede habilitada.
            if (!accepted) {
                setTimeout(() => opener?.isConnected && opener.focus(), 200);
            }

            return accepted;
        });
    }
}
