namespace BuenaOnda.PrintAgent.Printers;

/// <summary>Envía bytes sin procesar a las impresoras del sistema.</summary>
public interface IRawPrinter
{
    /// <summary>Nombres de las impresoras disponibles.</summary>
    Task<IReadOnlyList<string>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Encola el trabajo. Falla con <see cref="PrintException"/> si el sistema lo rechaza.</summary>
    Task PrintAsync(string printer, byte[] data, CancellationToken cancellationToken);
}

/// <summary>El sistema rechazó un trabajo; el mensaje se muestra al usuario.</summary>
public sealed class PrintException(string message) : Exception(message);
