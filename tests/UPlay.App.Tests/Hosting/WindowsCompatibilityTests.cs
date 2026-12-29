using UPlay.App.Hosting;
using Xunit;

namespace UPlay.App.Tests.Hosting;

public sealed class WindowsCompatibilityTests
{
    [Fact]
    public void MinimumBuild_IsWindows11_25H2()
    {
        Assert.Equal(26200, WindowsCompatibility.MinimumBuild);
    }

    [Theory]
    [InlineData(19045, false)]
    [InlineData(26100, false)]
    [InlineData(26199, false)]
    [InlineData(26200, true)]
    [InlineData(26300, true)]
    public void IsSupported_ComparesBuildWithMinimum(int build, bool expected)
    {
        Assert.Equal(expected, WindowsCompatibility.IsSupported(build));
    }
}
