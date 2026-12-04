using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace BuenaOnda.PrintAgent.Printers;

/// <summary>
/// Impresoras de Windows: el trabajo se encola como <c>RAW</c>, así que el driver no procesa los bytes ESC/POS.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsPrinter(ILogger<WindowsPrinter> logger) : IRawPrinter
{
    private const uint PrinterEnumLocal = 0x2;
    private const uint PrinterEnumConnections = 0x4;

    public Task<IReadOnlyList<string>> ListAsync(CancellationToken cancellationToken)
    {
        const uint flags = PrinterEnumLocal | PrinterEnumConnections;
        EnumPrinters(flags, null, 4, IntPtr.Zero, 0, out var needed, out _);

        if (needed == 0)
        {
            return Task.FromResult<IReadOnlyList<string>>([]);
        }

        var buffer = Marshal.AllocHGlobal((int)needed);

        try
        {
            if (!EnumPrinters(flags, null, 4, buffer, needed, out _, out var count))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            var size = Marshal.SizeOf<PrinterInfo4>();
            var names = new List<string>((int)count);

            for (var index = 0; index < count; index++)
            {
                var info = Marshal.PtrToStructure<PrinterInfo4>(buffer + (index * size));

                if (Marshal.PtrToStringUni(info.PrinterName) is { } name)
                {
                    names.Add(name);
                }
            }

            return Task.FromResult<IReadOnlyList<string>>(names);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    public Task PrintAsync(string printer, byte[] data, CancellationToken cancellationToken)
    {
        if (!OpenPrinter(printer, out var handle, IntPtr.Zero))
        {
            throw Fail("No se pudo abrir la impresora");
        }

        try
        {
            var document = new DocInfo1 { DocName = "Ticket Buena Onda", DataType = "RAW" };

            if (StartDocPrinter(handle, 1, ref document) == 0)
            {
                throw Fail("La impresora no aceptó el trabajo");
            }

            try
            {
                if (!StartPagePrinter(handle)
                    || !WritePrinter(handle, data, data.Length, out var written)
                    || written != data.Length)
                {
                    throw Fail("No se pudo enviar el ticket");
                }

                EndPagePrinter(handle);
            }
            finally
            {
                EndDocPrinter(handle);
            }
        }
        finally
        {
            ClosePrinter(handle);
        }

        return Task.CompletedTask;
    }

    private PrintException Fail(string message)
    {
        var error = new Win32Exception(Marshal.GetLastWin32Error());
        logger.LogWarning(error, "{Message}", message);
        return new PrintException($"{message}: {error.Message}");
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PrinterInfo4
    {
        public IntPtr PrinterName;
        public IntPtr ServerName;
        public uint Attributes;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DocInfo1
    {
        [MarshalAs(UnmanagedType.LPWStr)]
        public string DocName;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string? OutputFile;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string DataType;
    }

    [DllImport("winspool.drv", EntryPoint = "EnumPrintersW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool EnumPrinters(
        uint flags, string? name, uint level, IntPtr printerEnum, uint size, out uint needed, out uint returned);

    [DllImport("winspool.drv", EntryPoint = "OpenPrinterW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool OpenPrinter(string printerName, out IntPtr printer, IntPtr defaults);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool ClosePrinter(IntPtr printer);

    [DllImport("winspool.drv", EntryPoint = "StartDocPrinterW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int StartDocPrinter(IntPtr printer, int level, ref DocInfo1 document);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool EndDocPrinter(IntPtr printer);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool StartPagePrinter(IntPtr printer);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool EndPagePrinter(IntPtr printer);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool WritePrinter(IntPtr printer, byte[] bytes, int count, out int written);
}
