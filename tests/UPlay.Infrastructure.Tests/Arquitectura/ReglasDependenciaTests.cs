using UPlay.Application;
using UPlay.Infrastructure.Datos;
using Xunit;

namespace UPlay.Infrastructure.Tests.Arquitectura;

public sealed class ReglasDependenciaTests
{
    [Fact]
    public void Application_DoesNotReferenceInfrastructureOrApp()
    {
        var references = typeof(AppInfo).Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .Where(name => name.StartsWith("UPlay.", StringComparison.Ordinal))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Empty(references);
    }

    [Fact]
    public void Infrastructure_ReferencesApplicationAndNotApp()
    {
        var references = typeof(DataFolderInitializer).Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Contains("UPlay.Application", references, StringComparer.Ordinal);
        Assert.DoesNotContain("UPlay.App", references, StringComparer.Ordinal);
        Assert.DoesNotContain(references, name => name.StartsWith("UPlay.Platforms", StringComparison.Ordinal));
    }

    [Fact]
    public void ProductionAssemblies_DoNotDependOnWinUIOrWindowsAppSdk()
    {
        var assemblies = new[]
        {
            typeof(AppInfo).Assembly,
            typeof(DataFolderInitializer).Assembly
        };

        foreach (var assembly in assemblies)
        {
            var references = assembly
                .GetReferencedAssemblies()
                .Select(reference => reference.Name ?? string.Empty)
                .ToArray();

            Assert.DoesNotContain(references, name =>
                name.StartsWith("Microsoft.WindowsAppSDK", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("Microsoft.UI", StringComparison.OrdinalIgnoreCase)
                || name.Equals("WinRT.Runtime", StringComparison.OrdinalIgnoreCase));
        }
    }
}
