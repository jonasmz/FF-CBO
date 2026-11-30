import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { InputNumberModule } from '@openng/optimus-ui/inputnumber';

/** Importe de hasta dos decimales, apto para tacto. */
@Component({
    selector: 'app-money-input',
    imports: [ReactiveFormsModule, InputNumberModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-inputnumber [inputId]="inputId()" [formControl]="control()" mode="decimal" locale="es-AR" [min]="0" [maxFractionDigits]="2" styleClass="w-full" inputStyleClass="w-full min-h-[44px]" />`
})
export class MoneyInput {
    readonly control = input.required<FormControl<number | null>>();

    readonly inputId = input.required<string>();
}
