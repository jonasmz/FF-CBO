import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';

/** Botón que deja los filtros de la pantalla como al principio. Sin filtros puestos, no hace nada. */
@Component({
    selector: 'app-filter-reset',
    imports: [ButtonModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-button [attr.tabindex]="-1" label="Restablecer filtros" icon="pi pi-filter-slash" [outlined]="true" severity="secondary" [disabled]="!active()" styleClass="min-h-[44px]" (onClick)="reset.emit()" />`
})
export class FilterReset {
    /** Hay algún filtro distinto del inicial. */
    readonly active = input.required<boolean>();
    readonly reset = output<void>();
}
