import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, TemplateRef, computed, contentChild, input, linkedSignal, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { TableLazyLoadEvent, TableModule } from '@openng/optimus-ui/table';
import { Observable } from 'rxjs';
import { Page, PageRequest } from '@/app/core/api/page';
import { StateView } from '@/app/shared/state-view/state-view';

/**
 * Tabla paginada en el servidor. Las columnas y las filas se declaran como plantillas:
 *
 * ```html
 * <app-paged-table [source]="source()">
 *     <ng-template #columns><tr><th>Nombre</th></tr></ng-template>
 *     <ng-template #row let-item><tr><td>{{ item.name }}</td></tr></ng-template>
 * </app-paged-table>
 * ```
 *
 * Una `source` nueva (por ejemplo, al cambiar un filtro) vuelve a la primera página.
 */
@Component({
    selector: 'app-paged-table',
    imports: [NgTemplateOutlet, TableModule, StateView],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `@if (resource.error(); as failure) {
            <app-state-view [error]="failure" (retry)="reload()" />
        } @else {
            <p-table
                [value]="page()?.items ?? []"
                [lazy]="true"
                [lazyLoadOnInit]="false"
                [loading]="resource.isLoading()"
                [paginator]="true"
                [first]="first()"
                [rows]="rows()"
                [totalRecords]="page()?.total ?? 0"
                [rowsPerPageOptions]="[10, 20, 50, 100]"
                [showCurrentPageReport]="true"
                currentPageReportTemplate="{first} a {last} de {totalRecords}"
                (onLazyLoad)="onLazyLoad($event)"
            >
                <ng-template #header>
                    <ng-container [ngTemplateOutlet]="columns()" />
                </ng-template>
                <ng-template #body let-item>
                    <ng-container [ngTemplateOutlet]="row()" [ngTemplateOutletContext]="{ $implicit: item }" />
                </ng-template>
                <ng-template #emptymessage>
                    @if (!resource.isLoading()) {
                        <tr>
                            <td colspan="100" class="text-center! text-muted-color">{{ emptyMessage() }}</td>
                        </tr>
                    }
                </ng-template>
            </p-table>
        }`
})
export class PagedTable<T> {
    readonly source = input.required<(request: PageRequest) => Observable<Page<T>>>();

    readonly emptyMessage = input('No hay registros.');

    protected readonly columns = contentChild.required<TemplateRef<unknown>>('columns');

    protected readonly row = contentChild.required<TemplateRef<unknown>>('row');

    protected readonly rows = signal(20);

    protected readonly first = linkedSignal({ source: () => this.source(), computation: () => 0 });

    private readonly request = computed<PageRequest>(() => ({ page: Math.floor(this.first() / this.rows()) + 1, pageSize: this.rows() }));

    protected readonly resource = rxResource({
        params: () => ({ source: this.source(), request: this.request() }),
        stream: ({ params }) => params.source(params.request)
    });

    // Conserva la página anterior mientras llega la siguiente.
    protected readonly page = linkedSignal<Page<T> | undefined, Page<T> | undefined>({
        source: () => (this.resource.hasValue() ? this.resource.value() : undefined),
        computation: (value, previous) => value ?? previous?.value
    });

    /** Vuelve a leer la página actual, por ejemplo después de guardar. */
    reload(): void {
        this.resource.reload();
    }

    protected onLazyLoad(event: TableLazyLoadEvent): void {
        this.rows.set(event.rows ?? this.rows());
        this.first.set(event.first ?? 0);
    }
}
