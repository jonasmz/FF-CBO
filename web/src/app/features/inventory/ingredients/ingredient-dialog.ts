import { ChangeDetectionStrategy, Component, OnInit, inject, input, output } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { InputNumberModule } from '@openng/optimus-ui/inputnumber';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { Observable } from 'rxjs';
import { EntityDialog } from '@/app/shared/entity-dialog/entity-dialog';
import { FieldError } from '@/app/shared/field-error/field-error';
import { Ingredient, IngredientsApi } from './ingredients-api';

/** Alta y edición. El stock no se edita (RU-07-01). */
@Component({
    selector: 'app-ingredient-dialog',
    imports: [ReactiveFormsModule, InputNumberModule, InputTextModule, FieldError, EntityDialog],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<app-entity-dialog
        [header]="ingredient() ? 'Editar ingrediente' : 'Nuevo ingrediente'"
        [submitLabel]="ingredient() ? 'Guardar' : 'Crear ingrediente'"
        [form]="form"
        [save]="save"
        [codeFields]="{ 'ingredients.name_taken': 'name', 'ingredients.base_unit_locked': 'baseUnit' }"
        (saved)="saved.emit($event)"
        (outdated)="outdated.emit()"
        (closed)="closed.emit()"
    >
        <div [formGroup]="form" class="flex flex-col gap-6">
            <div>
                <label for="ingredientName" class="block font-medium mb-2">Nombre</label>
                <input pInputText id="ingredientName" autocomplete="off" formControlName="name" class="w-full" />
                <app-field-error [control]="form.controls.name" />
            </div>

            <div>
                <label for="ingredientBaseUnit" class="block font-medium mb-2">Unidad base</label>
                <input pInputText id="ingredientBaseUnit" autocomplete="off" formControlName="baseUnit" placeholder="g, ml, un…" class="w-full" />
                <app-field-error [control]="form.controls.baseUnit" />
            </div>

            <div>
                <label for="ingredientUnitPrice" class="block font-medium mb-2">Costo por unidad base</label>
                <p-inputnumber inputId="ingredientUnitPrice" formControlName="unitPrice" mode="decimal" locale="es-AR" [maxFractionDigits]="4" styleClass="w-full" inputStyleClass="w-full" />
                <app-field-error [control]="form.controls.unitPrice" />
            </div>
        </div>
    </app-entity-dialog>`
})
export class IngredientDialog implements OnInit {
    private readonly ingredients = inject(IngredientsApi);

    /** `null` para un alta. */
    readonly ingredient = input<Ingredient | null>(null);

    readonly saved = output<Ingredient>();

    readonly outdated = output<void>();

    readonly closed = output<void>();

    protected readonly form = new FormGroup({
        name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(120)] }),
        baseUnit: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(20)] }),
        unitPrice: new FormControl<number | null>(null, [Validators.required, Validators.min(0), Validators.max(9999999999.9999)])
    });

    ngOnInit(): void {
        const ingredient = this.ingredient();

        if (ingredient) {
            this.form.setValue({ name: ingredient.name, baseUnit: ingredient.baseUnit, unitPrice: ingredient.unitPrice });
        }
    }

    protected readonly save = (): Observable<Ingredient> => {
        const { name, baseUnit, unitPrice } = this.form.getRawValue();
        // El validador garantiza que el costo está cargado.
        const data = { name, baseUnit, unitPrice: unitPrice! };
        const ingredient = this.ingredient();

        return ingredient ? this.ingredients.update(ingredient.id, { ...data, isActive: ingredient.isActive, version: ingredient.version }) : this.ingredients.create(data);
    };
}
