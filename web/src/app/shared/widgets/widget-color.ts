export type WidgetColor = 'primary' | 'info' | 'success' | 'warning' | 'danger';

/** Clases completas (Tailwind las necesita literales). Fondos con contraste suficiente para texto blanco. */
export const FILLED: Record<WidgetColor, string> = {
    primary: 'bg-blue-700 text-white',
    info: 'bg-sky-700 text-white',
    success: 'bg-emerald-700 text-white',
    warning: 'bg-amber-700 text-white',
    danger: 'bg-red-700 text-white'
};

export const ICON_BOX: Record<WidgetColor, string> = {
    primary: 'bg-blue-700 text-white',
    info: 'bg-sky-700 text-white',
    success: 'bg-emerald-700 text-white',
    warning: 'bg-amber-700 text-white',
    danger: 'bg-red-700 text-white'
};

export const BAR: Record<WidgetColor, string> = {
    primary: 'bg-blue-600',
    info: 'bg-sky-600',
    success: 'bg-emerald-600',
    warning: 'bg-amber-600',
    danger: 'bg-red-600'
};
