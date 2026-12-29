using System.Globalization;
using Microsoft.Win32;
using UPlay.Application.Puertos;
using UPlay.Infrastructure.Datos;
using Xunit;

namespace UPlay.Infrastructure.Tests.Datos;

public sealed class RegistroConstanciaTests : IDisposable
{
    private const string SamplePath = @"C:\datos-de-prueba\GAME HUB";
    private readonly string _testSubKeyPath = $@"Software\GAME HUB-Tests-{Guid.NewGuid():N}";

    private static readonly DateTimeOffset SampleFirstRunUtc =
        new(2026, 12, 26, 10, 15, 3, 120, TimeSpan.Zero);

    public void Dispose()
    {
        DeleteTestKey();
    }

    [Fact]
    public void DefaultSubKeyPath_IsProductionKey()
    {
        Assert.Equal(@"Software\GAME HUB", RegistryFirstRunStore.DefaultSubKeyPath);
    }

    [Fact]
    public void Read_WhenKeyDoesNotExist_ReturnsNull()
    {
        var store = new RegistryFirstRunStore(_testSubKeyPath);

        var record = store.Read();

        Assert.Null(record);
    }

    [Fact]
    public void Write_ThenRead_RoundTripsRecord()
    {
        var record = new FirstRunRecord(SampleFirstRunUtc, SamplePath);
        var store = new RegistryFirstRunStore(_testSubKeyPath);

        store.Write(record);

        var reloaded = new RegistryFirstRunStore(_testSubKeyPath).Read();

        Assert.NotNull(reloaded);
        Assert.Equal(SampleFirstRunUtc, reloaded.FirstRunUtc);
        Assert.Equal(TimeSpan.Zero, reloaded.FirstRunUtc.Offset);
        Assert.Equal(SamplePath, reloaded.LastKnownPath);
    }

    [Fact]
    public void Write_StoresValuesAsRegSzWithUtcIso8601()
    {
        var record = new FirstRunRecord(
            new DateTimeOffset(2026, 12, 26, 12, 15, 3, 120, TimeSpan.FromHours(2)),
            SamplePath);
        var store = new RegistryFirstRunStore(_testSubKeyPath);

        store.Write(record);

        using var key = Registry.CurrentUser.OpenSubKey(_testSubKeyPath, writable: false)
            ?? throw new InvalidOperationException("La clave de prueba no existe.");
        Assert.Equal(RegistryValueKind.String, key.GetValueKind("FirstRunUtc"));
        Assert.Equal(RegistryValueKind.String, key.GetValueKind("LastKnownPath"));
        Assert.Equal(SamplePath, key.GetValue("LastKnownPath"));

        var storedUtc = Assert.IsType<string>(key.GetValue("FirstRunUtc"));
        Assert.EndsWith("Z", storedUtc);
        var parsed = DateTimeOffset.Parse(
            storedUtc,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
        Assert.Equal(SampleFirstRunUtc, parsed);
        Assert.Equal(TimeSpan.Zero, parsed.Offset);
    }

    [Fact]
    public void Write_WhenRecordAlreadyExists_OverwritesValues()
    {
        var store = new RegistryFirstRunStore(_testSubKeyPath);
        store.Write(new FirstRunRecord(
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            @"C:\datos-de-prueba\anterior"));

        var updated = new FirstRunRecord(SampleFirstRunUtc, SamplePath);
        store.Write(updated);

        var reloaded = store.Read();
        Assert.NotNull(reloaded);
        Assert.Equal(updated.FirstRunUtc, reloaded.FirstRunUtc);
        Assert.Equal(updated.LastKnownPath, reloaded.LastKnownPath);
    }

    [Fact]
    public void Read_WhenKeyExistsWithoutValues_ReturnsNull()
    {
        using (Registry.CurrentUser.CreateSubKey(_testSubKeyPath, writable: true)
            ?? throw new InvalidOperationException("No se pudo crear la clave de prueba."))
        {
        }

        var store = new RegistryFirstRunStore(_testSubKeyPath);

        Assert.Null(store.Read());
    }

    [Fact]
    public void Read_WhenFirstRunUtcIsInvalid_ThrowsFirstRunStoreUnavailableException()
    {
        using (var key = Registry.CurrentUser.CreateSubKey(_testSubKeyPath, writable: true)
            ?? throw new InvalidOperationException("No se pudo crear la clave de prueba."))
        {
            key.SetValue("FirstRunUtc", "no-es-una-fecha", RegistryValueKind.String);
            key.SetValue("LastKnownPath", SamplePath, RegistryValueKind.String);
        }

        var store = new RegistryFirstRunStore(_testSubKeyPath);

        Assert.Throws<FirstRunStoreUnavailableException>(() => store.Read());
    }

    [Fact]
    public void Read_WhenOnlyOneValueIsPresent_ThrowsFirstRunStoreUnavailableException()
    {
        using (var key = Registry.CurrentUser.CreateSubKey(_testSubKeyPath, writable: true)
            ?? throw new InvalidOperationException("No se pudo crear la clave de prueba."))
        {
            key.SetValue("LastKnownPath", SamplePath, RegistryValueKind.String);
        }

        var store = new RegistryFirstRunStore(_testSubKeyPath);

        Assert.Throws<FirstRunStoreUnavailableException>(() => store.Read());
    }

    private void DeleteTestKey()
    {
        Registry.CurrentUser.DeleteSubKeyTree(_testSubKeyPath, throwOnMissingSubKey: false);
    }
}
