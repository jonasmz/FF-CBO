import { ChangeDetectionStrategy, Component, effect, ElementRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';
import { AppMenu } from './app.menu';
import { LayoutService } from '@/app/layout/service/layout.service';

@Component({
    selector: 'app-sidebar',
    standalone: true,
    imports: [AppMenu],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="layout-sidebar">
        <app-menu />
    </div>`
})
export class AppSidebar {
    private readonly layoutService = inject(LayoutService);

    private readonly router = inject(Router);

    private readonly el = inject<ElementRef<HTMLElement>>(ElementRef);

    constructor() {
        this.router.events
            .pipe(
                filter((event) => event instanceof NavigationEnd),
                takeUntilDestroyed()
            )
            .subscribe((event) => this.onRouteChange(event.urlAfterRedirects));

        this.onRouteChange(this.router.url);

        // Con el menú abierto en pantallas chicas, un clic fuera lo cierra.
        effect((onCleanup) => {
            if (!this.layoutService.layoutState().mobileMenuActive) {
                return;
            }

            const listener = (event: MouseEvent) => {
                if (this.isOutsideClick(event.target as Node)) {
                    this.layoutService.layoutState.update((state) => ({ ...state, mobileMenuActive: false }));
                }
            };

            document.addEventListener('click', listener);
            onCleanup(() => document.removeEventListener('click', listener));
        });
    }

    private onRouteChange(path: string): void {
        this.layoutService.layoutState.update((state) => ({ ...state, activePath: path, mobileMenuActive: false }));
    }

    private isOutsideClick(target: Node): boolean {
        const menuButton = document.querySelector('.layout-menu-button');

        return !this.el.nativeElement.contains(target) && !menuButton?.contains(target);
    }
}
