using System.Security;
using Microsoft.Win32;
using UPlay.Application.Puertos;

namespace UPlay.Infrastructure.Sistema;

/// <summary>
/// Versión de Windows para el paquete de diagnósticos (RF-08). Lee <c>DisplayVersion</c> y
/// <c>CurrentBuild</c> de <c>HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion</c> en modo de
/// solo lectura (<c>OpenSubKey(..., writable: false)</c>), sin solicitar permisos de escritura.
/// Si la lectura falla devuelve un valor de reserva y no lanza excepción.
/// </summary>
public sealed class WindowsInfo : IWindowsInfo
{
    public const string DefaultSubKeyPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
    public const string UnknownValue = "Desconocido";

    private const string DisplayVersionValueName = "DisplayVersion";
    private const string CurrentBuildValueName = "CurrentBuild";

    public WindowsInfo()
        : this(DefaultSubKeyPath)
    {
    }

    public WindowsInfo(string subKeyPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subKeyPath);

        (DisplayVersion, Build) = ReadValues(subKeyPath);
    }

    public string DisplayVersion { get; }

    public string Build { get; }

    private static (string DisplayVersion, string Build) ReadValues(string subKeyPath)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(subKeyPath, writable: false);
            if (key is null)
            {
                return (UnknownValue, UnknownValue);
            }

            var displayVersion = key.GetValue(
                DisplayVersionValueName,
                defaultValue: null,
                RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
            var build = key.GetValue(
                CurrentBuildValueName,
                defaultValue: null,
                RegistryValueOptions.DoNotExpandEnvironmentNames) as string;

            return (
                string.IsNullOrWhiteSpace(displayVersion) ? UnknownValue : displayVersion,
                string.IsNullOrWhiteSpace(build) ? UnknownValue : build);
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException or ObjectDisposedException)
        {
            return (UnknownValue, UnknownValue);
        }
    }
}
