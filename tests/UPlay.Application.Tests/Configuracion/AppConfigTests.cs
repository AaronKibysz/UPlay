using System.Text.Json.Nodes;
using UPlay.Application.Configuracion;
using Xunit;

namespace UPlay.Application.Tests.Configuracion;

public sealed class AppConfigTests
{
    [Fact]
    public void DefaultConstructor_UsesSchemaVersionOne()
    {
        var config = new AppConfig();

        Assert.Equal(1, config.SchemaVersion);
        Assert.Equal(AppConfig.CurrentSchemaVersion, config.SchemaVersion);
    }

    [Fact]
    public void DefaultConstructor_HasEmptySettings()
    {
        var config = new AppConfig();

        Assert.NotNull(config.Settings);
        Assert.Empty(config.Settings);
    }

    [Fact]
    public void DefaultConstructor_CreatesIndependentSettingsObjects()
    {
        var first = new AppConfig();
        var second = new AppConfig();

        first.Settings["ficticio"] = JsonValue.Create("valor-de-prueba");

        Assert.Empty(second.Settings);
    }
}
