import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterModule } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';

/** Pantalla completa con un aviso y la vuelta al inicio. */
@Component({
    selector: 'app-message-page',
    imports: [ButtonModule, RouterModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<main class="flex items-center justify-center min-h-screen p-4">
        <div class="card flex flex-col items-center gap-4 text-center w-full max-w-120">
            <i [class]="'pi ' + icon() + ' text-5xl! text-primary'" aria-hidden="true"></i>
            <h1 class="text-3xl! m-0!">{{ heading() }}</h1>
            <p class="text-muted-color">{{ message() }}</p>
            <p-button [attr.tabindex]="-1" label="Volver al inicio" routerLink="/" />
        </div>
    </main>`
})
export class MessagePage {
    readonly icon = input.required<string>();

    readonly heading = input.required<string>();

    readonly message = input.required<string>();
}
