using System.Reflection;

namespace UPlay.Application;

/// <summary>Nombre y versión de la aplicación (RF-12). La versión se lee del ensamblado.</summary>
public static class AppInfo
{
    public const string Name = "GAME HUB";

    public static string Version { get; } = ReadVersion();

    private static string ReadVersion()
    {
        var assembly = typeof(AppInfo).Assembly;
        return assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString(3)
            ?? "0.0.0";
    }
}
