import { ToastStyle } from '@openng/optimus-ui/toast';

type RootStyle = (context: { instance: unknown }) => Record<string, unknown>;

/**
 * Corrige un defecto de Optimus UI 2.0.0: `p-toast` da `false` a los lados que no usa para ubicarse y Angular lo
 * rechaza (`NG0318`). Los estilos son un objeto compartido por todos los avisos, donde `false` se cambia por `null`.
 * Se llama una vez, en un contexto de inyección.
 */
export function fixToastPositionStyle(): void {
    const styles = new ToastStyle().inlineStyles as { root: RootStyle };
    const root = styles.root;

    styles.root = (context) => Object.fromEntries(Object.entries(root(context)).map(([property, value]) => [property, value === false ? null : value]));
}
