import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MessageModule } from '@openng/optimus-ui/message';
import { exhaustMap, timer } from 'rxjs';
import { HealthApi } from './health-api';

const CHECK_EVERY_MS = 10_000;

@Component({
    selector: 'app-home',
    imports: [MessageModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
        <h1 class="text-2xl!">Inicio</h1>
        <div role="status">
            @switch (available()) {
                @case (true) {
                    <p-message severity="success" icon="pi pi-check-circle">API disponible</p-message>
                }
                @case (false) {
                    <p-message severity="error" icon="pi pi-times-circle">API no disponible</p-message>
                }
                @default {
                    <p-message severity="secondary" icon="pi pi-spinner pi-spin">Comprobando la API…</p-message>
                }
            }
        </div>
    </div>`
})
export class Home {
    private readonly health = inject(HealthApi);

    protected readonly available = toSignal(timer(0, CHECK_EVERY_MS).pipe(exhaustMap(() => this.health.isReady())));
}
