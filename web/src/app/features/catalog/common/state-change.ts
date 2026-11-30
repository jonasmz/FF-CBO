import { Injectable, inject, signal } from '@angular/core';
import { Observable, finalize } from 'rxjs';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';

/** Cambio de estado desde una fila del listado, de a uno por vez. Cada pantalla provee el suyo. */
@Injectable()
export class StateChange {
    private readonly notifier = inject(Notifier);

    readonly changing = signal(false);

    /** `reload` se llama siempre: con éxito o sin él, la fila pudo haber cambiado. */
    apply(request: Observable<unknown>, done: { summary: string; detail: string }, reload: () => void): void {
        if (this.changing()) {
            return;
        }

        this.changing.set(true);
        request.pipe(finalize(() => this.changing.set(false))).subscribe({
            next: () => {
                this.notifier.success(done.summary, done.detail);
                reload();
            },
            error: (error: ApiError) => {
                // Los demás avisos los muestra el interceptor.
                if (!error.isModifiedConflict && !error.isUnavailable && error.status !== 403 && error.status !== 429) {
                    this.notifier.warn('No se pudo cambiar el estado', error.message);
                }

                reload();
            }
        });
    }
}
