import { ChangeDetectionStrategy, Component, OnInit, inject, input, output } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { InputNumberModule } from '@openng/optimus-ui/inputnumber';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { Observable } from 'rxjs';
import { FieldError } from '@/app/shared/field-error/field-error';
import { EntityDialog } from '@/app/shared/entity-dialog/entity-dialog';
import { DiningTable, TablesApi } from './tables-api';

@Component({
    selector: 'app-table-dialog',
    imports: [ReactiveFormsModule, InputNumberModule, InputTextModule, FieldError, EntityDialog],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<app-entity-dialog
        [header]="table() ? 'Editar mesa' : 'Nueva mesa'"
        [submitLabel]="table() ? 'Guardar' : 'Crear mesa'"
        [form]="form"
        [save]="save"
        [codeFields]="{ 'tables.number_taken': 'tableNumber' }"
        (saved)="saved.emit($event)"
        (outdated)="outdated.emit()"
        (closed)="closed.emit()"
    >
        <div [formGroup]="form" class="flex flex-col gap-6">
            <div>
                <label for="tableNumber" class="block font-medium mb-2">Número</label>
                <p-inputnumber inputId="tableNumber" formControlName="tableNumber" [useGrouping]="false" [maxFractionDigits]="0" styleClass="w-full" inputStyleClass="w-full" />
                <app-field-error [control]="form.controls.tableNumber" />
            </div>

            <div>
                <label for="tableName" class="block font-medium mb-2">Nombre (opcional)</label>
                <input pInputText id="tableName" autocomplete="off" formControlName="name" class="w-full" />
                <app-field-error [control]="form.controls.name" />
            </div>

            <div>
                <label for="tableCapacity" class="block font-medium mb-2">Capacidad</label>
                <p-inputnumber inputId="tableCapacity" formControlName="capacity" [useGrouping]="false" [maxFractionDigits]="0" styleClass="w-full" inputStyleClass="w-full" />
                <app-field-error [control]="form.controls.capacity" />
            </div>
        </div>
    </app-entity-dialog>`
})
export class TableDialog implements OnInit {
    private readonly tables = inject(TablesApi);

    /** `null` para un alta. */
    readonly table = input<DiningTable | null>(null);

    readonly saved = output<DiningTable>();

    readonly outdated = output<void>();

    readonly closed = output<void>();

    protected readonly form = new FormGroup({
        tableNumber: new FormControl<number | null>(null, [Validators.required, Validators.min(1), Validators.max(2147483647)]),
        name: new FormControl('', { nonNullable: true, validators: Validators.maxLength(80) }),
        capacity: new FormControl<number | null>(null, [Validators.required, Validators.min(1), Validators.max(32767)])
    });

    ngOnInit(): void {
        const table = this.table();

        if (table) {
            this.form.setValue({ tableNumber: table.tableNumber, name: table.name ?? '', capacity: table.capacity });
        }
    }

    protected readonly save = (): Observable<DiningTable> => {
        const { tableNumber, name, capacity } = this.form.getRawValue();
        // Los validadores garantizan que los dos números están cargados.
        const data = { tableNumber: tableNumber!, name: name.trim() || null, capacity: capacity! };
        const table = this.table();

        return table ? this.tables.update(table.id, { ...data, isActive: table.isActive, version: table.version }) : this.tables.create(data);
    };
}
