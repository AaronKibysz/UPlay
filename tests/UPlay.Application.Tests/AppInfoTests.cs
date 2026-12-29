using System.Reflection;
using UPlay.Application;
using Xunit;

namespace UPlay.Application.Tests;

public sealed class AppInfoTests
{
    [Fact]
    public void Name_IsGameHub()
    {
        Assert.Equal("GAME HUB", AppInfo.Name);
    }

    [Fact]
    public void Version_MatchesAssemblyInformationalVersion()
    {
        var informational = typeof(AppInfo).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        Assert.NotNull(informational);
        Assert.Equal(informational, AppInfo.Version);
    }

    [Fact]
    public void Version_MatchesProjectVersion()
    {
        Assert.Equal("0.1.0", AppInfo.Version);
    }
}
