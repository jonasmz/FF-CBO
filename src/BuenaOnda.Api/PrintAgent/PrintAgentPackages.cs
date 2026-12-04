using System.Formats.Tar;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BuenaOnda.Api.PrintAgent;

/// <summary>
/// Arma el paquete descargable del agente de impresión: lo publicado por <c>publish.sh</c> en
/// <c>{Directory}/{plataforma}</c>, con <c>appsettings.json</c> apuntando al origen de la aplicación.
/// </summary>
internal sealed class PrintAgentPackages(IConfiguration configuration, IWebHostEnvironment environment)
{
    private const string Root = "buena-onda-print-agent";
    private const string SettingsFile = "appsettings.json";

    private readonly string directory = Path.GetFullPath(
        configuration["PrintAgent:Directory"] ?? "print-agent",
        environment.ContentRootPath);

    /// <summary>Origen fijo de la aplicación web; si falta, se usa el del pedido.</summary>
    private readonly string? allowedOrigin = configuration["PrintAgent:AllowedOrigin"];

    public static bool IsPlatform(string platform) => platform is "windows" or "linux";

    /// <summary>El paquete en un archivo temporal que se borra al cerrarlo, o <c>null</c> si no se publicó.</summary>
    public PrintAgentPackage? Create(string platform, HttpRequest request)
    {
        var source = Path.Combine(directory, platform);

        if (!Directory.Exists(source))
        {
            return null;
        }

        var origin = string.IsNullOrWhiteSpace(allowedOrigin) ? $"{request.Scheme}://{request.Host}" : allowedOrigin;
        var settings = Settings(source, origin);
        var files = Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories)
            .Select(path => (Path: path, Name: $"{Root}/{Path.GetRelativePath(source, path).Replace('\\', '/')}"))
            .ToList();

        var stream = new FileStream(
            Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()),
            FileMode.CreateNew,
            FileAccess.ReadWrite,
            FileShare.None,
            bufferSize: 81920,
            FileOptions.DeleteOnClose);

        try
        {
            if (platform == "windows")
            {
                WriteZip(stream, files, settings);
                stream.Position = 0;
                return new PrintAgentPackage(stream, "application/zip", $"{Root}-windows-x64.zip");
            }

            WriteTarGz(stream, files, settings);
            stream.Position = 0;
            return new PrintAgentPackage(stream, "application/gzip", $"{Root}-linux-x64.tar.gz");
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    private static byte[] Settings(string source, string origin)
    {
        var path = Path.Combine(source, SettingsFile);
        var root = File.Exists(path) ? JsonNode.Parse(File.ReadAllText(path))!.AsObject() : [];

        if (root["Agent"] is not JsonObject agent)
        {
            agent = [];
            root["Agent"] = agent;
        }

        agent["AllowedOrigins"] = new JsonArray(origin.TrimEnd('/'));

        return JsonSerializer.SerializeToUtf8Bytes(root, new JsonSerializerOptions { WriteIndented = true });
    }

    private static void WriteZip(Stream stream, List<(string Path, string Name)> files, byte[] settings)
    {
        using var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);

        // El ejecutable ya viene comprimido: comprimir de nuevo solo gasta tiempo.
        using (var entry = zip.CreateEntry($"{Root}/{SettingsFile}").Open())
        {
            entry.Write(settings);
        }

        foreach (var (path, name) in files.Where(file => !IsSettings(file.Name)))
        {
            zip.CreateEntryFromFile(path, name, CompressionLevel.Fastest);
        }
    }

    private static void WriteTarGz(Stream stream, List<(string Path, string Name)> files, byte[] settings)
    {
        using var gzip = new GZipStream(stream, CompressionLevel.Fastest, leaveOpen: true);
        using var tar = new TarWriter(gzip, TarEntryFormat.Pax, leaveOpen: true);

        tar.WriteEntry(Entry($"{Root}/{SettingsFile}", new MemoryStream(settings), DateTimeOffset.UtcNow));

        foreach (var (path, name) in files.Where(file => !IsSettings(file.Name)))
        {
            using var data = File.OpenRead(path);
            tar.WriteEntry(Entry(name, data, File.GetLastWriteTimeUtc(path)));
        }
    }

    private static PaxTarEntry Entry(string name, Stream data, DateTimeOffset modified)
    {
        const UnixFileMode readable = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead;
        const UnixFileMode executable = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

        // El ejecutable y los scripts conservan el permiso de ejecución al extraerlos.
        var isExecutable = name == $"{Root}/{Root}" || name.EndsWith(".sh", StringComparison.Ordinal);

        return new PaxTarEntry(TarEntryType.RegularFile, name)
        {
            DataStream = data,
            Mode = isExecutable ? readable | executable : readable,
            ModificationTime = modified,
        };
    }

    private static bool IsSettings(string name) => name == $"{Root}/{SettingsFile}";
}

internal sealed record PrintAgentPackage(Stream Content, string ContentType, string FileName);
