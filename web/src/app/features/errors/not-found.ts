import { ChangeDetectionStrategy, Component } from '@angular/core';
import { MessagePage } from '@/app/shared/message-page/message-page';

@Component({
    selector: 'app-not-found',
    imports: [MessagePage],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<app-message-page icon="pi-search" heading="Página no encontrada" message="La dirección que abrió no existe." />`
})
export class NotFound {}
