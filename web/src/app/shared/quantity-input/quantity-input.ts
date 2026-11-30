import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { InputNumberModule } from '@openng/optimus-ui/inputnumber';

/** Cantidad vendida, de hasta tres decimales, con botones aptos para tacto. */
@Component({
    selector: 'app-quantity-input',
    imports: [ReactiveFormsModule, InputNumberModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-inputnumber
        [inputId]="inputId()"
        [formControl]="control()"
        mode="decimal"
        locale="es-AR"
        [min]="0"
        [maxFractionDigits]="3"
        [showButtons]="true"
        buttonLayout="horizontal"
        incrementButtonIcon="pi pi-plus"
        decrementButtonIcon="pi pi-minus"
        incrementButtonClass="min-w-[44px]"
        decrementButtonClass="min-w-[44px]"
        styleClass="w-full"
        inputStyleClass="w-full min-h-[44px] text-center"
    />`
})
export class QuantityInput {
    readonly control = input.required<FormControl<number | null>>();

    readonly inputId = input.required<string>();
}
