/**
 * Corrige un defecto de Optimus UI 2.0.0: con el texto seleccionado, como queda al llegar con Tab, `p-inputnumber`
 * trata Enter como un carácter y reemplaza el valor por 0. Se detiene el evento antes de que lo reciba; el envío
 * del formulario, que es la acción por defecto, se mantiene.
 */
export function keepNumberOnEnter(document: Document): void {
    document.addEventListener(
        'keypress',
        (event) => {
            if (event.key === 'Enter' && (event.target as Element).closest?.('p-inputnumber')) {
                event.stopPropagation();
            }
        },
        { capture: true }
    );
}
