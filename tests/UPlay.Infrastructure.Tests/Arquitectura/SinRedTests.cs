using UPlay.Application;
using UPlay.Infrastructure.Datos;
using Xunit;

namespace UPlay.Infrastructure.Tests.Arquitectura;

public sealed class SinRedTests
{
    [Fact]
    public void ProductionAssemblies_DoNotReferenceSystemNet()
    {
        var assemblies = new[]
        {
            typeof(AppInfo).Assembly,
            typeof(DataFolderInitializer).Assembly
        };

        foreach (var assembly in assemblies)
        {
            var networkReferences = assembly
                .GetReferencedAssemblies()
                .Select(reference => reference.Name ?? string.Empty)
                .Where(IsNetworkAssembly)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();

            Assert.True(
                networkReferences.Length == 0,
                $"{assembly.GetName().Name} referencia ensamblados de red: {string.Join(", ", networkReferences)}");
        }
    }

    private static bool IsNetworkAssembly(string name)
    {
        return name.StartsWith("System.Net", StringComparison.Ordinal)
            || name.StartsWith("System.Net.Http", StringComparison.OrdinalIgnoreCase);
    }
}
