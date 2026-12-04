import { Injectable, computed, signal } from '@angular/core';

/* Tipos mínimos de WebUSB que se usan: TypeScript no los incluye. */
interface UsbEndpoint {
    endpointNumber: number;
    direction: 'in' | 'out';
    type: 'bulk' | 'interrupt' | 'isochronous';
}

interface UsbAlternate {
    interfaceClass: number;
    endpoints: UsbEndpoint[];
}

interface UsbInterface {
    interfaceNumber: number;
    alternate: UsbAlternate;
}

interface UsbDevice {
    productName?: string;
    manufacturerName?: string;
    opened: boolean;
    configuration: { interfaces: UsbInterface[] } | null;
    open(): Promise<void>;
    close(): Promise<void>;
    selectConfiguration(value: number): Promise<void>;
    claimInterface(number: number): Promise<void>;
    releaseInterface(number: number): Promise<void>;
    transferOut(endpoint: number, data: BufferSource): Promise<{ status: string }>;
    forget?(): Promise<void>;
}

interface Usb extends EventTarget {
    getDevices(): Promise<UsbDevice[]>;
    requestDevice(options: { filters: { classCode?: number }[] }): Promise<UsbDevice>;
}

/** Clase USB de las impresoras. */
const PRINTER_CLASS = 7;

/** Bytes por transferencia; los tickets largos se envían en partes. */
const CHUNK = 4096;

export type PrinterStatus = 'unsupported' | 'unpaired' | 'ready';

/** Error de impresión con un mensaje para mostrar. */
export class PrinterError extends Error {}

/**
 * Impresora ESC/POS conectada por USB a esta PC, por WebUSB (SPEC-F10). La autorización la guarda el navegador:
 * al volver a abrir la aplicación se recupera sin preguntar.
 */
@Injectable({ providedIn: 'root' })
export class UsbPrinter {
    private readonly usb = (navigator as unknown as { usb?: Usb }).usb;

    private readonly device = signal<UsbDevice | null>(null);

    /** Los envíos van de a uno: dos tickets no se mezclan. */
    private queue: Promise<unknown> = Promise.resolve();

    readonly status = computed<PrinterStatus>(() => (!this.usb ? 'unsupported' : this.device() ? 'ready' : 'unpaired'));

    readonly name = computed(() => {
        const device = this.device();

        return device ? [device.manufacturerName, device.productName].filter(Boolean).join(' ') || 'Impresora USB' : null;
    });

    constructor() {
        if (!this.usb) {
            return;
        }

        void this.restore();
        // Desconectada, deja de figurar en getDevices(); al reconectarla vuelve sin pedir permiso.
        this.usb.addEventListener('connect', () => void this.restore());
        this.usb.addEventListener('disconnect', () => void this.restore());
    }

    /**
     * Pide al usuario elegir la impresora. Con `anyDevice` lista todos los dispositivos, para las impresoras que
     * no se anuncian como tales. Devuelve `false` si cerró el selector sin elegir.
     */
    async pair(anyDevice = false): Promise<boolean> {
        if (!this.usb) {
            throw new PrinterError('Este navegador no permite conectar impresoras USB. Use Chrome.');
        }

        try {
            const device = await this.usb.requestDevice({ filters: anyDevice ? [] : [{ classCode: PRINTER_CLASS }] });

            this.device.set(device);
            return true;
        } catch (error) {
            if (error instanceof DOMException && error.name === 'NotFoundError') {
                return false;
            }

            throw new PrinterError('No se pudo vincular la impresora.');
        }
    }

    /** Quita el permiso del navegador sobre la impresora. */
    async forget(): Promise<void> {
        const device = this.device();

        this.device.set(null);

        if (device?.opened) {
            await device.close().catch(() => undefined);
        }

        await device?.forget?.();
        await this.restore();
    }

    /** Envía los bytes a la impresora. */
    print(bytes: Uint8Array): Promise<void> {
        const job = this.queue.then(() => this.send(bytes));

        this.queue = job.catch(() => undefined);
        return job;
    }

    private async restore(): Promise<void> {
        const devices = (await this.usb?.getDevices()) ?? [];
        const current = this.device();

        this.device.set(current && devices.includes(current) ? current : (devices[0] ?? null));
    }

    private async send(bytes: Uint8Array): Promise<void> {
        const device = this.device();

        if (!device) {
            throw new PrinterError('No hay una impresora vinculada y conectada a esta PC.');
        }

        let claimed: number | null = null;

        try {
            if (!device.opened) {
                await device.open();
            }

            if (device.configuration === null) {
                await device.selectConfiguration(1);
            }

            const { number, endpoint } = this.outEndpoint(device);

            try {
                await device.claimInterface(number);
            } catch {
                throw new PrinterError('El sistema está usando la impresora y no la libera. Revise la preparación de la PC (docs/impresora.md).');
            }

            claimed = number;

            for (let offset = 0; offset < bytes.length; offset += CHUNK) {
                const result = await device.transferOut(endpoint, bytes.slice(offset, offset + CHUNK));

                if (result.status !== 'ok') {
                    throw new PrinterError('La impresora no aceptó los datos. Revise el papel y la tapa.');
                }
            }
        } catch (error) {
            throw error instanceof PrinterError ? error : new PrinterError('No se pudo imprimir. Revise que la impresora esté encendida y conectada.');
        } finally {
            if (claimed !== null) {
                await device.releaseInterface(claimed).catch(() => undefined);
            }

            await device.close().catch(() => undefined);
        }
    }

    /** La interfaz de impresora, o la primera con salida *bulk*, y su *endpoint* de salida. */
    private outEndpoint(device: UsbDevice): { number: number; endpoint: number } {
        const interfaces = device.configuration?.interfaces ?? [];
        const candidates = [...interfaces.filter((item) => item.alternate.interfaceClass === PRINTER_CLASS), ...interfaces];

        for (const item of candidates) {
            const out = item.alternate.endpoints.find((endpoint) => endpoint.direction === 'out' && endpoint.type === 'bulk');

            if (out) {
                return { number: item.interfaceNumber, endpoint: out.endpointNumber };
            }
        }

        throw new PrinterError('El dispositivo elegido no parece una impresora.');
    }
}
