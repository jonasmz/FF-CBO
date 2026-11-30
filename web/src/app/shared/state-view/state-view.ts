import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';
import { MessageModule } from '@openng/optimus-ui/message';
import { ProgressSpinnerModule } from '@openng/optimus-ui/progressspinner';

/** Estados de carga, vacío y error con reintento (RU-G-10). El contenido se muestra cuando hay datos. */
@Component({
    selector: 'app-state-view',
    imports: [ButtonModule, MessageModule, ProgressSpinnerModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `@if (error(); as failure) {
            <div class="flex flex-col items-center gap-4 py-8 text-center" role="alert">
                <p-message severity="error">{{ failure.message }}</p-message>
                <p-button label="Reintentar" icon="pi pi-refresh" styleClass="min-h-[44px]" (onClick)="retry.emit()" />
            </div>
        } @else if (loading()) {
            <div class="flex justify-center py-8" role="status">
                <p-progressspinner ariaLabel="Cargando" />
            </div>
        } @else if (empty()) {
            <p class="text-center text-muted-color py-8">{{ emptyMessage() }}</p>
        } @else {
            <ng-content />
        }`
})
export class StateView {
    readonly loading = input(false);

    readonly error = input<Error | null | undefined>(null);

    readonly empty = input(false);

    readonly emptyMessage = input('No hay datos para mostrar.');

    readonly retry = output<void>();
}
