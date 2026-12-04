using System.Diagnostics;

namespace BuenaOnda.PrintAgent.Printers;

/// <summary>Impresoras de CUPS, con las herramientas <c>lpstat</c> y <c>lp</c>; no requiere permisos especiales.</summary>
public sealed class CupsPrinter(ILogger<CupsPrinter> logger) : IRawPrinter
{
    public async Task<IReadOnlyList<string>> ListAsync(CancellationToken cancellationToken)
    {
        var (exitCode, output, _) = await RunAsync("lpstat", ["-e"], null, cancellationToken);

        return exitCode == 0
            ? [.. output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)]
            : [];
    }

    public async Task PrintAsync(string printer, byte[] data, CancellationToken cancellationToken)
    {
        // -o raw: los bytes ESC/POS llegan a la impresora sin filtros.
        var (exitCode, _, error) = await RunAsync("lp", ["-d", printer, "-o", "raw"], data, cancellationToken);

        if (exitCode != 0)
        {
            logger.LogWarning("lp terminó con {ExitCode}: {Error}", exitCode, error);
            throw new PrintException($"CUPS rechazó el trabajo: {error.Trim()}");
        }
    }

    private static async Task<(int ExitCode, string Output, string Error)> RunAsync(
        string command,
        string[] arguments,
        byte[]? input,
        CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo(command)
        {
            RedirectStandardInput = input is not null,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        try
        {
            using var process = Process.Start(start)
                ?? throw new PrintException($"No se pudo ejecutar {command}.");

            if (input is not null)
            {
                await process.StandardInput.BaseStream.WriteAsync(input, cancellationToken);
                process.StandardInput.Close();
            }

            var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var error = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);

            return (process.ExitCode, await output, await error);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            throw new PrintException($"No se encontró {command}: instale CUPS.");
        }
    }
}
