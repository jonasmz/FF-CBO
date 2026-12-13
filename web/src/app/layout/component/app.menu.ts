import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { MenuItem } from '@openng/optimus-ui/api';
import { AppMenuitem } from './app.menuitem';
import { Role } from '@/app/core/auth/session';
import { SessionStore } from '@/app/core/auth/session-store';

/** Sin `roles`, la entrada es para todos. */
type MenuEntry = MenuItem & { roles?: Role[] };

const MENU: (MenuItem & { items: MenuEntry[] })[] = [
    { label: 'General', items: [{ label: 'Inicio', icon: 'pi pi-fw pi-home', routerLink: ['/'] }] },
    {
        label: 'Operación',
        items: [
            { label: 'Salón', icon: 'pi pi-fw pi-th-large', routerLink: ['/floor'] },
            { label: 'Ventas', icon: 'pi pi-fw pi-receipt', routerLink: ['/sales'] },
            { label: 'Anulaciones y reintegros', icon: 'pi pi-fw pi-undo', routerLink: ['/reversals'] },
            { label: 'Caja actual', icon: 'pi pi-fw pi-wallet', routerLink: ['/cash'] },
            { label: 'Impresora', icon: 'pi pi-fw pi-print', routerLink: ['/printer'] },
            { label: 'Historial de cajas', icon: 'pi pi-fw pi-history', routerLink: ['/cash/sessions'], roles: ['ADMIN'] }
        ]
    },
    {
        label: 'Catálogo',
        items: [
            { label: 'Categorías', icon: 'pi pi-fw pi-tags', routerLink: ['/catalog/categories'], roles: ['ADMIN'] },
            { label: 'Productos', icon: 'pi pi-fw pi-shopping-bag', routerLink: ['/catalog/menu-items'], roles: ['ADMIN'] },
            { label: 'Combos', icon: 'pi pi-fw pi-box', routerLink: ['/catalog/combos'], roles: ['ADMIN'] },
            { label: 'Mesas', icon: 'pi pi-fw pi-table', routerLink: ['/catalog/tables'], roles: ['ADMIN'] },
            { label: 'Descuentos', icon: 'pi pi-fw pi-percentage', routerLink: ['/catalog/discounts'], roles: ['ADMIN'] },
            { label: 'Medios de pago', icon: 'pi pi-fw pi-credit-card', routerLink: ['/catalog/payment-methods'], roles: ['ADMIN'] }
        ]
    },
    { label: 'Inventario', items: [{ label: 'Ingredientes', icon: 'pi pi-fw pi-box', routerLink: ['/inventory/ingredients'], roles: ['ADMIN'] }] },
    {
        label: 'Compras',
        items: [
            { label: 'Proveedores', icon: 'pi pi-fw pi-truck', routerLink: ['/purchasing/suppliers'], roles: ['ADMIN'] },
            { label: 'Órdenes de compra', icon: 'pi pi-fw pi-shopping-cart', routerLink: ['/purchasing/orders'], roles: ['ADMIN'] }
        ]
    },
    {
        label: 'Administración',
        items: [
            { label: 'Restaurante', icon: 'pi pi-fw pi-building', routerLink: ['/admin/settings'], roles: ['ADMIN'] },
            { label: 'Empleados', icon: 'pi pi-fw pi-id-card', routerLink: ['/admin/employees'], roles: ['ADMIN'] },
            { label: 'Usuarios', icon: 'pi pi-fw pi-users', routerLink: ['/admin/users'], roles: ['ADMIN'] },
            { label: 'Agente de impresión', icon: 'pi pi-fw pi-download', routerLink: ['/admin/print-agent'], roles: ['ADMIN'] },
            { label: 'Código QR del menú', icon: 'pi pi-fw pi-qrcode', routerLink: ['/admin/menu-qr'], roles: ['ADMIN'] },
            { label: 'Reportes', icon: 'pi pi-fw pi-chart-bar', routerLink: ['/reports'], roles: ['ADMIN'] },
            { label: 'Auditoría', icon: 'pi pi-fw pi-list-check', routerLink: ['/audit'], roles: ['ADMIN'] }
        ]
    },
    { label: 'Mi cuenta', items: [{ label: 'Mi contraseña', icon: 'pi pi-fw pi-key', routerLink: ['/account/password'] }] }
];

@Component({
    selector: 'app-menu',
    standalone: true,
    imports: [AppMenuitem],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<ul class="layout-menu">
        @for (item of model(); track item.label) {
            @if (!item.separator) {
                <li app-menuitem [item]="item" [root]="true"></li>
            } @else {
                <li class="menu-separator"></li>
            }
        }
    </ul>`
})
export class AppMenu {
    private readonly user = inject(SessionStore).user;

    /** Solo las secciones del rol de la sesión (RU-01-09). */
    readonly model = computed<MenuItem[]>(() => {
        const role = this.user()?.role;
        const allowed = (entry: MenuEntry) => !entry.roles || (!!role && entry.roles.includes(role));

        return MENU.map((section) => ({ ...section, items: section.items.filter(allowed) })).filter((section) => section.items.length > 0);
    });
}
