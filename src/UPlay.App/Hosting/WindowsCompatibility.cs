namespace UPlay.App.Hosting;

/// <summary>
/// Comprobación de versión mínima de Windows (PQ-04: Windows 11 25H2, build 26200 o posterior).
/// El TFM se compila contra 10.0.26100 porque el SDK 10.0.405 no incluye una versión mayor;
/// esta comprobación en tiempo de ejecución aplica el mínimo acordado.
/// </summary>
public static class WindowsCompatibility
{
    public const int MinimumBuild = 26200;

    public static bool IsSupported(int build) => build >= MinimumBuild;

    public static bool IsCurrentOsSupported(out int build)
    {
        build = Environment.OSVersion.Version.Build;
        return IsSupported(build);
    }
}
