import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

/** Venta de una solicitud, con acceso a su detalle. */
@Component({
    selector: 'app-sale-link',
    imports: [RouterLink],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<a class="inline-flex flex-col justify-center min-h-[44px] text-primary" [routerLink]="['/sales', saleId()]">
        <span class="whitespace-nowrap">{{ name() }}</span>
        <small>#{{ saleId() }}</small>
    </a>`
})
export class SaleLink {
    readonly saleId = input.required<number>();

    readonly name = input.required<string>();
}
