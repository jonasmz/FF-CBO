import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterModule } from '@angular/router';
import { ConfirmDialogModule } from '@openng/optimus-ui/confirmdialog';
import { ToastModule } from '@openng/optimus-ui/toast';
import { LayoutService } from '@/app/layout/service/layout.service';

@Component({
    selector: 'app-root',
    standalone: true,
    imports: [RouterModule, ConfirmDialogModule, ToastModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<router-outlet />
        <p-toast />
        <p-confirmdialog [style]="{ width: 'min(28rem, 95vw)' }" />`
})
export class AppComponent {
    // Aplica el tema recordado también en las pantallas sin layout.
    private readonly layoutService = inject(LayoutService);
}
