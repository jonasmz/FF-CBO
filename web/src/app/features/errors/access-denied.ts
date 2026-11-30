import { ChangeDetectionStrategy, Component } from '@angular/core';
import { MessagePage } from '@/app/shared/message-page/message-page';

@Component({
    selector: 'app-access-denied',
    imports: [MessagePage],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<app-message-page icon="pi-lock" heading="Sin permiso" message="Su usuario no tiene permiso para ver esta página." />`
})
export class AccessDenied {}
