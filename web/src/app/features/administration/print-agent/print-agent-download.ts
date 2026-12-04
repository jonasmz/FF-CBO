import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';
import { ApiClient } from '@/app/core/api/api-client';
import { Notifier } from '@/app/core/notifications/notifier';

type Platform = 'windows' | 'linux';

const FILE_NAMES: Record<Platform, string> = {
    windows: 'buena-onda-print-agent-windows-x64.zip',
    linux: 'buena-onda-print-agent-linux-x64.tar.gz'
};

/** Descarga del agente de impresión para instalarlo como servicio en las PC de caja (docs/impresora.md). */
@Component({
    selector: 'app-print-agent-download',
    imports: [ButtonModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card max-w-5xl flex flex-col gap-6">
        <h1 class="text-2xl! m-0">Agente de impresión</h1>
        <p class="m-0 text-muted-color">
            Programa que se instala en cada PC de caja y pasa los tickets a su impresora. No requiere instalar nada más: ya viene configurado para esta aplicación y queda corriendo como servicio, también después de reiniciar.
        </p>

        <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
            <section class="border border-surface rounded-border p-4 flex flex-col gap-3" aria-labelledby="agentWindows">
                <h2 id="agentWindows" class="text-lg! m-0"><i class="pi pi-microsoft mr-2" aria-hidden="true"></i>Windows 10 u 11 (64 bits)</h2>
                <ol class="m-0 pl-5 flex flex-col gap-1">
                    <li>Descargar el archivo y extraerlo.</li>
                    <li>Abrir <strong>instalar.cmd</strong> y aceptar el pedido de permisos de administrador.</li>
                    <li>Queda instalado como el servicio <strong>Buena Onda - Agente de impresión</strong>.</li>
                </ol>
                <small class="text-muted-color">Para quitarlo, abrir <strong>desinstalar.cmd</strong>.</small>
                <p-button label="Descargar para Windows" icon="pi pi-download" styleClass="min-h-[44px]" [loading]="busy() === 'windows'" [disabled]="busy() !== null" (onClick)="download('windows')" />
            </section>

            <section class="border border-surface rounded-border p-4 flex flex-col gap-3" aria-labelledby="agentLinux">
                <h2 id="agentLinux" class="text-lg! m-0"><i class="pi pi-desktop mr-2" aria-hidden="true"></i>Linux con systemd (64 bits)</h2>
                <ol class="m-0 pl-5 flex flex-col gap-1">
                    <li>Descargar el archivo y extraerlo: <code>tar xzf {{ fileNames.linux }}</code></li>
                    <li>Ejecutar <code>sudo ./buena-onda-print-agent/instalar.sh</code></li>
                    <li>Queda instalado como el servicio <strong>buena-onda-print-agent</strong>.</li>
                </ol>
                <small class="text-muted-color">Para quitarlo: <code>sudo ./buena-onda-print-agent/desinstalar.sh</code></small>
                <p-button label="Descargar para Linux" icon="pi pi-download" styleClass="min-h-[44px]" [loading]="busy() === 'linux'" [disabled]="busy() !== null" (onClick)="download('linux')" />
            </section>
        </div>

        <p class="m-0 text-muted-color">
            Para actualizar el agente, descargarlo de nuevo e instalarlo encima. Después, elegir la impresora en <strong>Operación → Impresora</strong> desde esa PC.
        </p>
    </div>`
})
export class PrintAgentDownload {
    private readonly api = inject(ApiClient);
    private readonly notifier = inject(Notifier);

    protected readonly fileNames = FILE_NAMES;
    protected readonly busy = signal<Platform | null>(null);

    protected download(platform: Platform): void {
        this.busy.set(platform);
        this.api.getBlob(`/print-agent/${platform}`).subscribe({
            next: (blob) => {
                const link = document.createElement('a');

                link.href = URL.createObjectURL(blob);
                link.download = FILE_NAMES[platform];
                link.click();
                URL.revokeObjectURL(link.href);
                this.busy.set(null);
            },
            error: () => {
                this.busy.set(null);
                this.notifier.error('No se pudo descargar el agente de impresión.');
            }
        });
    }
}
