import { Injectable, inject } from '@angular/core';
import { MessageService } from '@openng/optimus-ui/api';

/** Avisos emergentes. */
@Injectable({ providedIn: 'root' })
export class Notifier {
    private readonly messages = inject(MessageService);

    success(summary: string, detail?: string): void {
        this.messages.add({ severity: 'success', summary, detail, life: 4000 });
    }

    warn(summary: string, detail?: string): void {
        this.messages.add({ severity: 'warn', summary, detail, life: 8000 });
    }

    error(summary: string, detail?: string): void {
        this.messages.add({ severity: 'error', summary, detail, sticky: true });
    }
}
