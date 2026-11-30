import { ChangeDetectionStrategy, Component, computed, effect, inject } from '@angular/core';
import { NgClass } from '@angular/common';
import { RouterModule } from '@angular/router';
import { AppTopbar } from './app.topbar';
import { AppSidebar } from './app.sidebar';
import { AppFooter } from './app.footer';
import { LayoutService } from '@/app/layout/service/layout.service';

@Component({
    selector: 'app-layout',
    standalone: true,
    imports: [AppTopbar, AppSidebar, RouterModule, AppFooter, NgClass],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="layout-wrapper" [ngClass]="containerClass()">
        <app-topbar />
        <app-sidebar />
        <div class="layout-main-container">
            <div class="layout-main">
                <router-outlet />
            </div>
            <app-footer />
        </div>
        <div class="layout-mask"></div>
    </div>`
})
export class AppLayout {
    private readonly layoutService = inject(LayoutService);

    readonly containerClass = computed(() => {
        const { menuMode } = this.layoutService.layoutConfig();
        const state = this.layoutService.layoutState();
        return {
            'layout-overlay': menuMode === 'overlay',
            'layout-static': menuMode === 'static',
            'layout-static-inactive': state.staticMenuDesktopInactive && menuMode === 'static',
            'layout-overlay-active': state.overlayMenuActive,
            'layout-mobile-active': state.mobileMenuActive
        };
    });

    constructor() {
        effect(() => document.body.classList.toggle('blocked-scroll', this.layoutService.layoutState().mobileMenuActive));
    }
}
