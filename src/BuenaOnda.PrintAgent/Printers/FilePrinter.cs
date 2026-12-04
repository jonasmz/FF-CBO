namespace BuenaOnda.PrintAgent.Printers;

/// <summary>
/// Modo de prueba: agrega la impresora <c>Archivo</c>, que guarda cada trabajo como <c>.bin</c>; las demás van a
/// las impresoras del sistema.
/// </summary>
public sealed class FilePrinter(IRawPrinter system, string directory) : IRawPrinter
{
    public const string Name = "Archivo";

    public async Task<IReadOnlyList<string>> ListAsync(CancellationToken cancellationToken) =>
        [Name, .. await system.ListAsync(cancellationToken)];

    public async Task PrintAsync(string printer, byte[] data, CancellationToken cancellationToken)
    {
        if (printer != Name)
        {
            await system.PrintAsync(printer, data, cancellationToken);
            return;
        }

        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"ticket-{DateTime.Now:yyyyMMdd-HHmmss-fff}.bin");
        await File.WriteAllBytesAsync(path, data, cancellationToken);
    }
}
