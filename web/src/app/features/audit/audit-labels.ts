import { UserAccount } from '@/app/features/identity/users/users-api';
import { AuditEvent } from './audit-api';

export const ENTITY_TYPES: Record<string, string> = {
    cash_register_session: 'Caja',
    category: 'Categoría',
    dining_table: 'Mesa',
    discount: 'Descuento',
    employee: 'Empleado',
    ingredient: 'Ingrediente',
    menu_item: 'Producto',
    payment_method: 'Medio de pago',
    purchase_order: 'Orden de compra',
    recipe: 'Receta',
    restaurant_settings: 'Restaurante',
    role: 'Rol',
    sale: 'Venta',
    sale_adjustment: 'Anulación o cortesía',
    sale_refund: 'Reintegro',
    supplier: 'Proveedor',
    user: 'Usuario'
};

export const EVENT_TYPES: Record<string, string> = {
    'adjustments.cancelled': 'Ajuste cancelado',
    'adjustments.confirmed': 'Ajuste confirmado',
    'adjustments.requested': 'Ajuste solicitado',
    'cash.movement_recorded': 'Movimiento de caja',
    'cash.payment_method_changed': 'Cambio en medio de pago',
    'cash.session_closed': 'Cierre de caja',
    'cash.session_opened': 'Apertura de caja',
    'catalog.price_changed': 'Cambio de precio',
    'categories.created': 'Categoría creada',
    'categories.deactivated': 'Categoría desactivada',
    'categories.updated': 'Categoría modificada',
    'discounts.changed': 'Cambio en descuento',
    'employees.created': 'Empleado creado',
    'employees.deactivated': 'Empleado desactivado',
    'employees.updated': 'Empleado modificado',
    'identity.account_locked': 'Cuenta bloqueada',
    'identity.logged_in': 'Inicio de sesión',
    'identity.logged_out': 'Cierre de sesión',
    'identity.login_failed': 'Inicio de sesión fallido',
    'identity.password_changed': 'Contraseña cambiada',
    'identity.password_change_failed': 'Cambio de contraseña fallido',
    'identity.password_reset': 'Contraseña restablecida',
    'identity.password_set_by_admin': 'Contraseña definida por un administrador',
    'identity.refresh_token_reused': 'Sesión reutilizada',
    'identity.role_created': 'Rol creado',
    'identity.session_refreshed': 'Sesión renovada',
    'identity.session_revoked': 'Sesión revocada',
    'identity.user_activated': 'Usuario activado',
    'identity.user_created': 'Usuario creado',
    'identity.user_deactivated': 'Usuario desactivado',
    'identity.user_updated': 'Usuario modificado',
    'inventory.adjustment_recorded': 'Ajuste de stock',
    'inventory.ingredient_created': 'Ingrediente creado',
    'inventory.ingredient_updated': 'Ingrediente modificado',
    'inventory.recipe_changed': 'Cambio de receta',
    'inventory.waste_recorded': 'Merma registrada',
    'menu_items.created': 'Producto creado',
    'combos.image_changed': 'Imagen de combo cargada',
    'combos.image_removed': 'Imagen de combo quitada',
    'menu_items.image_changed': 'Imagen de producto cargada',
    'menu_items.image_removed': 'Imagen de producto quitada',
    'menu_items.deactivated': 'Producto desactivado',
    'menu_items.updated': 'Producto modificado',
    'purchases.cancelled': 'Compra cancelada',
    'purchases.created': 'Compra creada',
    'purchases.ordered': 'Compra pedida',
    'purchases.received': 'Compra recibida',
    'purchases.supplier_changed': 'Cambio en proveedor',
    'refunds.cancelled': 'Reintegro cancelado',
    'refunds.confirmed': 'Reintegro confirmado',
    'refunds.requested': 'Reintegro solicitado',
    'sales.cancelled': 'Venta cancelada',
    'sales.completed': 'Venta completada',
    'sales.discount_applied': 'Descuento aplicado',
    'sales.discount_removed': 'Descuento quitado',
    'sales.item_added': 'Línea agregada',
    'sales.item_changed': 'Línea modificada',
    'sales.item_removed': 'Línea quitada',
    'sales.opened': 'Venta abierta',
    'sales.payment_recorded': 'Cobro registrado',
    'settings.updated': 'Configuración modificada',
    'tables.created': 'Mesa creada',
    'tables.deactivated': 'Mesa desactivada',
    'tables.updated': 'Mesa modificada',
    'users.employee_linked': 'Empleado vinculado',
    'users.employee_unlinked': 'Empleado desvinculado'
};

/** Un tipo sin nombre conocido se muestra tal cual. */
export function labelOf(labels: Record<string, string>, type: string): string {
    return Object.hasOwn(labels, type) ? labels[type] : type;
}

export function entityName(event: AuditEvent): string {
    const name = labelOf(ENTITY_TYPES, event.entityType);

    return event.entityId === null ? name : `${name} #${event.entityId}`;
}

export function actorName(users: UserAccount[], event: AuditEvent): string {
    if (event.actorType === 'SYSTEM') {
        return 'Sistema';
    }

    if (event.userId === null) {
        return 'Usuario eliminado';
    }

    return users.find((user) => user.id === event.userId)?.email ?? `Usuario #${event.userId}`;
}
