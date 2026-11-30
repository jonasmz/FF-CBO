import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Tarjeta de las pantallas de acceso, fuera del layout. */
@Component({
    selector: 'app-auth-card',
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<main class="bg-surface-50 dark:bg-surface-950 flex items-center justify-center min-h-screen p-4">
        <div class="w-full max-w-136 rounded-[56px] p-[0.3rem]" style="background: linear-gradient(180deg, var(--primary-color) 10%, transparent 30%)">
            <div class="bg-surface-0 dark:bg-surface-900 rounded-[53px] py-16 px-8 sm:px-16">
                <div class="text-center mb-8">
                    <h1 class="text-3xl! mb-4!">Buena Onda</h1>
                    <p class="text-muted-color font-medium">{{ subtitle() }}</p>
                </div>

                <ng-content />
            </div>
        </div>
    </main>`
})
export class AuthCard {
    readonly subtitle = input.required<string>();
}
