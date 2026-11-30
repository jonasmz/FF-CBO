import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterModule } from '@angular/router';
import { LayoutService } from '@/app/layout/service/layout.service';

@Component({
    selector: 'app-root',
    standalone: true,
    imports: [RouterModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<router-outlet />`
})
export class AppComponent {
    // Aplica el tema recordado también en las pantallas sin layout.
    private readonly layoutService = inject(LayoutService);
}
