import { Injectable, signal } from '@angular/core';

/** Dirección del agente local de impresión (SPEC-F10). Solo escucha en la propia PC. */
export const PRINT_AGENT_URL = 'http://127.0.0.1:17845';

/** Espera máxima de cada pedido al agente. */
const TIMEOUT_MS = 5000;

export type AgentStatus = 'checking' | 'offline' | 'ready';

/** Error de impresión con un mensaje para mostrar. */
export class PrinterError extends Error {}

const OFFLINE = 'No se pudo conectar con el agente de impresión. Revise que esté corriendo en esta PC.';

/**
 * Cliente del agente local de impresión. Usa `fetch` y no el cliente de la API: el agente no es la API, no lleva
 * el token ni la dirección base.
 */
@Injectable({ providedIn: 'root' })
export class PrintAgent {
    readonly status = signal<AgentStatus>('checking');

    /** Impresoras del sistema, según el agente. */
    readonly printers = signal<string[]>([]);

    readonly version = signal<string | null>(null);

    /** Los envíos van de a uno: dos tickets no se mezclan. */
    private queue: Promise<unknown> = Promise.resolve();

    /** Consulta el agente y sus impresoras. Nunca falla: el resultado queda en {@link status}. */
    async refresh(): Promise<void> {
        this.status.set('checking');

        try {
            const response = await fetch(`${PRINT_AGENT_URL}/printers`, { signal: AbortSignal.timeout(TIMEOUT_MS) });

            if (!response.ok) {
                throw new Error();
            }

            const body = (await response.json()) as { version: string; printers: string[] };

            this.printers.set(body.printers);
            this.version.set(body.version);
            this.status.set('ready');
        } catch {
            this.printers.set([]);
            this.version.set(null);
            this.status.set('offline');
        }
    }

    /** Envía los bytes ESC/POS a la impresora indicada. */
    print(printer: string | null, bytes: Uint8Array): Promise<void> {
        const job = this.queue.then(() => this.send(printer, bytes));

        this.queue = job.catch(() => undefined);
        return job;
    }

    private async send(printer: string | null, bytes: Uint8Array): Promise<void> {
        if (!printer) {
            throw new PrinterError('No hay una impresora elegida en esta PC.');
        }

        let response: Response;

        try {
            response = await fetch(`${PRINT_AGENT_URL}/print?printer=${encodeURIComponent(printer)}`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/octet-stream' },
                body: bytes as BodyInit,
                signal: AbortSignal.timeout(TIMEOUT_MS)
            });
        } catch {
            this.status.set('offline');
            throw new PrinterError(OFFLINE);
        }

        if (!response.ok) {
            const body = (await response.json().catch(() => null)) as { message?: string } | null;

            throw new PrinterError(body?.message ?? 'El agente no pudo imprimir el ticket.');
        }
    }
}
