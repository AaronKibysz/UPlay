using System.Globalization;
using Microsoft.Win32;
using UPlay.Application.Puertos;

namespace UPlay.Infrastructure.Datos;

/// <summary>Constancia de primer arranque en HKCU\Software\GAME HUB (plan.md, sección 5.1.1).</summary>
public sealed class RegistryFirstRunStore : IFirstRunStore
{
    public const string DefaultSubKeyPath = @"Software\GAME HUB";

    private const string FirstRunUtcValueName = "FirstRunUtc";
    private const string LastKnownPathValueName = "LastKnownPath";
    private const string FirstRunUtcFormat = "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'";

    private readonly string _subKeyPath;

    public RegistryFirstRunStore()
        : this(DefaultSubKeyPath)
    {
    }

    public RegistryFirstRunStore(string subKeyPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subKeyPath);

        _subKeyPath = subKeyPath;
    }

    public FirstRunRecord? Read()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(_subKeyPath, writable: false);
            if (key is null)
            {
                return null;
            }

            var rawFirstRunUtc = key.GetValue(
                FirstRunUtcValueName,
                defaultValue: null,
                RegistryValueOptions.DoNotExpandEnvironmentNames);
            var rawLastKnownPath = key.GetValue(
                LastKnownPathValueName,
                defaultValue: null,
                RegistryValueOptions.DoNotExpandEnvironmentNames);

            if (rawFirstRunUtc is null && rawLastKnownPath is null)
            {
                return null;
            }

            if (rawFirstRunUtc is not string firstRunUtcText
                || rawLastKnownPath is not string lastKnownPath
                || string.IsNullOrWhiteSpace(lastKnownPath)
                || !DateTimeOffset.TryParseExact(
                    firstRunUtcText,
                    FirstRunUtcFormat,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var firstRunUtc))
            {
                throw new FirstRunStoreUnavailableException(
                    "The first-run record contains invalid data.");
            }

            return new FirstRunRecord(firstRunUtc, lastKnownPath);
        }
        catch (FirstRunStoreUnavailableException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new FirstRunStoreUnavailableException(
                "The first-run record could not be read.",
                ex);
        }
    }

    public void Write(FirstRunRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentException.ThrowIfNullOrWhiteSpace(record.LastKnownPath);

        using var key = Registry.CurrentUser.CreateSubKey(_subKeyPath, writable: true);
        if (key is null)
        {
            throw new InvalidOperationException("The first-run record registry key could not be created.");
        }

        key.SetValue(
            FirstRunUtcValueName,
            record.FirstRunUtc.ToUniversalTime().ToString(FirstRunUtcFormat, CultureInfo.InvariantCulture),
            RegistryValueKind.String);
        key.SetValue(LastKnownPathValueName, record.LastKnownPath, RegistryValueKind.String);
    }
}
