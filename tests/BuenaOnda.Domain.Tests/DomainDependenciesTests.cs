using System.Text.Json;

namespace BuenaOnda.Domain.Tests;

public class DomainDependenciesTests
{
    [Fact]
    public void Domain_does_not_depend_on_external_packages()
    {
        // project.assets.json refleja lo que NuGet resolvió, incluido lo heredado de Directory.Build.props.
        var assetsPath = Path.Combine(
            FindSolutionDirectory(), "src", "BuenaOnda.Domain", "obj", "project.assets.json");
        using var assets = JsonDocument.Parse(File.ReadAllText(assetsPath));

        // "libraries" reúne los paquetes (directos y transitivos) y los proyectos referenciados.
        var libraries = assets.RootElement.GetProperty("libraries")
            .EnumerateObject()
            .Select(library => library.Name);
        var frameworks = assets.RootElement.GetProperty("project").GetProperty("frameworks")
            .EnumerateObject()
            .SelectMany(framework => framework.Value.GetProperty("frameworkReferences").EnumerateObject())
            .Select(reference => reference.Name);

        Assert.Empty(libraries);
        Assert.Equal(["Microsoft.NETCore.App"], frameworks);
    }

    private static string FindSolutionDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "BuenaOnda.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("No se encontró BuenaOnda.slnx.");
    }
}
