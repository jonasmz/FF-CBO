import { ChangeDetectionStrategy, Component, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import QRCode from 'qrcode';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';

const escapeHtml = (text: string): string => text.replace(/[&<>"']/g, (c) => `&#${c.charCodeAt(0)};`);

/** Código QR del menú público (`/menu`) para imprimir con las impresoras del sistema, desde el navegador. */
@Component({
    selector: 'app-menu-qr',
    imports: [FormsModule, ButtonModule, InputTextModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card max-w-5xl flex flex-col gap-6">
        <h1 class="text-2xl! m-0">Código QR del menú</h1>
        <p class="m-0 text-muted-color">Quien lo escanee llega al menú público. Se imprime con cualquier impresora del sistema desde el diálogo de impresión del navegador.</p>

        <div class="grid grid-cols-1 lg:grid-cols-2 gap-8 items-start">
            <div class="flex flex-col gap-4">
                <div>
                    <label for="qrUrl" class="block font-medium mb-2">Dirección del menú</label>
                    <input pInputText id="qrUrl" class="w-full" [ngModel]="url()" (ngModelChange)="url.set($event)" />
                    <small class="block mt-1 text-muted-color">Debe ser una dirección alcanzable por los clientes. Si se accede desde una dirección interna, corregirla aquí.</small>
                </div>
                <div>
                    <label for="qrTitle" class="block font-medium mb-2">Texto sobre el código</label>
                    <input pInputText id="qrTitle" class="w-full" [ngModel]="title()" (ngModelChange)="title.set($event)" />
                </div>
                <p-button label="Imprimir" icon="pi pi-print" styleClass="min-h-[44px]" [disabled]="!image()" (onClick)="print()" />
            </div>

            <div class="flex flex-col items-center gap-3 border border-surface rounded-border p-6">
                <strong class="text-xl text-center">{{ title() }}</strong>
                @if (image(); as src) {
                    <img [src]="src" alt="Código QR que lleva al menú público" width="280" height="280" />
                } @else {
                    <p class="m-0 text-muted-color">Ingrese una dirección válida.</p>
                }
                <small class="text-muted-color break-all text-center">{{ url() }}</small>
            </div>
        </div>
    </div>`
})
export class MenuQr {
    private readonly notifier = inject(Notifier);

    protected readonly url = signal(`${window.location.origin}/menu`);
    protected readonly title = signal(`Escaneá y mirá el menú de ${inject(AppSettings).name()}`);
    protected readonly image = signal<string | null>(null);

    constructor() {
        effect((onCleanup) => {
            const value = this.url().trim();
            let stale = false;

            onCleanup(() => (stale = true));

            if (!value) {
                this.image.set(null);

                return;
            }

            QRCode.toDataURL(value, { width: 1024, margin: 2, errorCorrectionLevel: 'M' })
                .then((src) => !stale && this.image.set(src))
                .catch(() => !stale && this.image.set(null));
        });
    }

    protected print(): void {
        const src = this.image();

        if (!src) {
            return;
        }

        const frame = document.createElement('iframe');

        frame.style.cssText = 'position:fixed;right:0;bottom:0;width:0;height:0;border:0';
        const label = `<section><h1>${escapeHtml(this.title())}</h1><img src="${src}" alt=""><p>${escapeHtml(this.url())}</p></section>`;

        frame.srcdoc = `<!DOCTYPE html><html lang="es"><head><meta charset="utf-8"><title>Código QR del menú</title>
<style>@page{size:A4 portrait;margin:0}html,body{margin:0}body{font-family:sans-serif;text-align:center}
section{box-sizing:border-box;height:148.5mm;padding:10mm 15mm;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:5mm}
section+section{border-top:1px dashed #999}
h1{font-size:16pt;margin:0}img{width:60mm;height:60mm}p{font-size:9pt;margin:0;word-break:break-all}</style></head>
<body>${label}${label}</body></html>`;
        frame.onload = () => {
            frame.contentWindow?.addEventListener('afterprint', () => frame.remove());
            frame.contentWindow?.focus();
            frame.contentWindow?.print();
        };
        frame.onerror = () => this.notifier.error('No se pudo abrir la impresión.');
        document.body.appendChild(frame);
    }
}
