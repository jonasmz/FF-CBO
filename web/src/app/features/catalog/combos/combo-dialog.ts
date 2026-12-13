import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormArray, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputNumberModule } from '@openng/optimus-ui/inputnumber';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { SelectModule } from '@openng/optimus-ui/select';
import { TextareaModule } from '@openng/optimus-ui/textarea';
import { Observable, map, startWith } from 'rxjs';
import { EntityDialog } from '@/app/shared/entity-dialog/entity-dialog';
import { FieldError } from '@/app/shared/field-error/field-error';
import { MoneyPipe } from '@/app/shared/format/format.pipes';
import { comboPrice } from '@/app/shared/money/money';
import { QuantityInput } from '@/app/shared/quantity-input/quantity-input';
import { StateView } from '@/app/shared/state-view/state-view';
import { DISCOUNT_TYPE_NAMES, DiscountType } from '../discounts/discounts-api';
import { MenuItem, MenuItemsApi } from '../menu-items/menu-items-api';
import { Combo, ComboData, ComboItem, CombosApi } from './combos-api';

type Row = FormGroup<{ menuItemId: FormControl<number | null>; quantity: FormControl<number | null> }>;

/** Un producto no se repite: se indica su cantidad. */
function uniqueProducts(rows: AbstractControl): ValidationErrors | null {
    const ids = (rows as FormArray<Row>).controls.map((row) => row.controls.menuItemId.value).filter((id) => id !== null);

    return new Set(ids).size < ids.length ? { duplicateProduct: true } : null;
}

function newRow(item?: ComboItem): Row {
    return new FormGroup({
        menuItemId: new FormControl<number | null>(item?.menuItemId ?? null, Validators.required),
        quantity: new FormControl<number | null>(item?.quantity ?? 1, [Validators.required, Validators.min(0.001), Validators.max(999999999.999)])
    });
}

@Component({
    selector: 'app-combo-dialog',
    imports: [ReactiveFormsModule, ButtonModule, InputNumberModule, InputTextModule, SelectModule, TextareaModule, EntityDialog, FieldError, MoneyPipe, QuantityInput, StateView],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<app-entity-dialog
        [header]="combo() ? 'Editar combo' : 'Nuevo combo'"
        [submitLabel]="combo() ? 'Guardar' : 'Crear combo'"
        width="42rem"
        [form]="form"
        [codeFields]="{ 'combos.discount_exceeds_price': 'discountValue' }"
        [save]="save"
        (saved)="saved.emit($event)"
        (outdated)="outdated.emit()"
        (closed)="closed.emit()"
    >
        <div [formGroup]="form" class="flex flex-col gap-6">
            <div>
                <label for="comboName" class="block font-medium mb-2">Nombre</label>
                <input pInputText id="comboName" autocomplete="off" formControlName="name" class="w-full" />
                <app-field-error [control]="form.controls.name" />
            </div>

            <div>
                <label for="comboDescription" class="block font-medium mb-2">Descripción (opcional)</label>
                <textarea pTextarea id="comboDescription" formControlName="description" rows="2" class="w-full"></textarea>
                <app-field-error [control]="form.controls.description" />
            </div>

            <fieldset class="flex flex-col gap-3 border-0 p-0 m-0">
                <legend class="font-medium mb-2">Productos</legend>

                <app-state-view [loading]="products.isLoading()" [error]="products.error()" (retry)="products.reload()">
                    <div formArrayName="items" class="flex flex-col gap-3">
                        @for (row of rows.controls; track row; let index = $index) {
                            <div [formGroupName]="index" class="grid grid-cols-[1fr_auto] sm:grid-cols-[1fr_11rem_auto] gap-2 items-start">
                                <div class="col-span-2 sm:col-span-1 min-w-0">
                                    <p-select
                                        [inputId]="'comboProduct' + index"
                                        [ariaLabel]="'Producto ' + (index + 1)"
                                        formControlName="menuItemId"
                                        [options]="options()"
                                        placeholder="Elegir producto"
                                        [filter]="true"
                                        filterBy="label"
                                        appendTo="body"
                                        styleClass="w-full min-h-[44px] items-center"
                                    />
                                    <app-field-error [control]="row.controls.menuItemId" />
                                    @if (isRepeated(index)) {
                                        <small class="block mt-1 text-red-700 dark:text-red-400" role="alert">El producto ya está en el combo.</small>
                                    }
                                </div>

                                <div>
                                    <app-quantity-input [inputId]="'comboQuantity' + index" [control]="row.controls.quantity" />
                                    <app-field-error [control]="row.controls.quantity" />
                                </div>

                                <p-button icon="pi pi-trash" severity="danger" [text]="true" [rounded]="true" ariaLabel="Quitar producto" title="Quitar" styleClass="min-h-[44px] min-w-[44px]" (onClick)="rows.removeAt(index)" />
                            </div>
                        }
                    </div>

                    <p-button label="Agregar producto" icon="pi pi-plus" [outlined]="true" styleClass="min-h-[44px] mt-3" (onClick)="add()" />
                </app-state-view>
            </fieldset>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-6">
                <div>
                    <label for="comboDiscountType" class="block font-medium mb-2">Tipo de descuento</label>
                    <p-select inputId="comboDiscountType" formControlName="discountType" [options]="types" appendTo="body" styleClass="w-full" />
                    <app-field-error [control]="form.controls.discountType" />
                </div>

                <div>
                    <label for="comboDiscountValue" class="block font-medium mb-2">{{ form.controls.discountType.value === 'PERCENTAGE' ? 'Porcentaje' : 'Importe' }}</label>
                    <p-inputnumber inputId="comboDiscountValue" formControlName="discountValue" mode="decimal" locale="es-AR" [maxFractionDigits]="2" styleClass="w-full" inputStyleClass="w-full" />
                    <app-field-error [control]="form.controls.discountValue" />
                </div>
            </div>

            <dl class="grid grid-cols-[1fr_auto] gap-x-4 gap-y-1 m-0 border-t border-surface pt-4" aria-live="polite">
                <dt>Precio de lista</dt>
                <dd class="m-0 text-right">{{ price() ? (price()!.listPrice | money) : '—' }}</dd>
                <dt>Descuento</dt>
                <dd class="m-0 text-right">{{ price()?.discountAmount != null ? (price()!.discountAmount! | money) : '—' }}</dd>
                <dt class="font-semibold">Precio final</dt>
                <dd class="m-0 text-right font-semibold">{{ price()?.finalPrice != null ? (price()!.finalPrice! | money) : '—' }}</dd>
            </dl>
        </div>
    </app-entity-dialog>`
})
export class ComboDialog implements OnInit {
    private readonly combos = inject(CombosApi);
    private readonly menuItems = inject(MenuItemsApi);

    /** `null` para un alta. */
    readonly combo = input<Combo | null>(null);

    readonly saved = output<Combo>();

    readonly outdated = output<void>();

    readonly closed = output<void>();

    protected readonly types = Object.entries(DISCOUNT_TYPE_NAMES).map(([value, label]) => ({ value, label }));

    protected readonly rows = new FormArray<Row>([], uniqueProducts);

    // Los límites según el tipo y el mínimo de unidades los valida la API (RU-G-01).
    protected readonly form = new FormGroup({
        name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(120)] }),
        description: new FormControl('', { nonNullable: true, validators: Validators.maxLength(500) }),
        items: this.rows,
        discountType: new FormControl<DiscountType>('PERCENTAGE', { nonNullable: true, validators: Validators.required }),
        discountValue: new FormControl<number | null>(null, [Validators.required, Validators.min(0.01), Validators.max(9999999999.99)])
    });

    // Se ofrecen todos: el combo admite productos que hoy no se venden.
    protected readonly products = rxResource({ stream: () => this.menuItems.all() });

    private readonly byId = computed(() => new Map<number, MenuItem>((this.products.hasValue() ? this.products.value() : []).map((product) => [product.id, product])));

    protected readonly options = computed(() => [...this.byId().values()].map((product) => ({ value: product.id, label: product.isOffered ? product.name : `${product.name} (no se ofrece)` })));

    private readonly values = toSignal(
        this.form.valueChanges.pipe(
            startWith(null),
            map(() => this.form.getRawValue())
        ),
        { requireSync: true }
    );

    protected readonly price = computed(() => {
        // Se vuelve a leer al cargar el diálogo con un combo existente.
        this.values();
        const { items, discountType, discountValue } = this.form.getRawValue();

        return comboPrice(
            items.map((row) => ({ unitPrice: (row.menuItemId === null ? undefined : this.byId().get(row.menuItemId)?.price) ?? null, quantity: row.quantity })),
            discountType,
            discountValue
        );
    });

    ngOnInit(): void {
        const combo = this.combo();

        if (combo) {
            combo.items.forEach((item) => this.rows.push(newRow(item)));
            const { name, description, discountType, discountValue } = combo;
            this.form.patchValue({ name, description: description ?? '', discountType, discountValue });
        } else {
            this.add();
        }
    }

    protected add(): void {
        this.rows.push(newRow());
    }

    /** Señala la segunda aparición y las siguientes. */
    protected isRepeated(index: number): boolean {
        const id = this.rows.at(index).controls.menuItemId.value;

        return id !== null && this.rows.controls.findIndex((row) => row.controls.menuItemId.value === id) < index;
    }

    protected readonly save = (): Observable<Combo> => {
        const { name, description, items, discountType, discountValue } = this.form.getRawValue();
        // Los validadores garantizan que cada línea y el valor están completos.
        const data: ComboData = {
            name,
            description: description || null,
            discountType,
            discountValue: discountValue!,
            items: items.map((row) => ({ menuItemId: row.menuItemId!, quantity: row.quantity! }))
        };
        const combo = this.combo();

        return combo ? this.combos.update(combo.id, { ...data, isActive: combo.isActive, version: combo.version }) : this.combos.create(data);
    };
}
