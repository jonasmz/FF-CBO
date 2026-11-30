import { ChangeDetectionStrategy, Component } from '@angular/core';
import { MessagePage } from '@/app/shared/message-page/message-page';

@Component({
    selector: 'app-server-error',
    imports: [MessagePage],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<app-message-page icon="pi-exclamation-circle" heading="Ocurrió un error" message="No se pudo completar la operación. Intente nuevamente." />`
})
export class ServerError {}
