import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
    standalone: true,
    selector: 'app-footer',
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="layout-footer">Buena Onda</div>`
})
export class AppFooter {}
