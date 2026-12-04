namespace BuenaOnda.PrintAgent;

/// <summary>Configuración del agente, en la sección <c>Agent</c>.</summary>
public sealed class AgentOptions
{
    public const string Section = "Agent";

    /// <summary>Puerto en 127.0.0.1. La aplicación web usa 17845.</summary>
    public int Port { get; set; } = 17845;

    /// <summary>Orígenes de la aplicación web que pueden usar el agente, por ejemplo <c>https://dominio</c>.</summary>
    public string[] AllowedOrigins { get; set; } = [];

    /// <summary>Si tiene valor, se ofrece la impresora <c>Archivo</c>, que guarda cada trabajo en esta carpeta.</summary>
    public string? DumpDirectory { get; set; }

    /// <summary>Tamaño máximo de un trabajo, en bytes.</summary>
    public int MaxJobBytes { get; set; } = 64 * 1024;
}
