using UPlay.App.ViewModels;
using Xunit;

namespace UPlay.App.Tests.Ajustes;

public sealed class DiagnosticsDestinationGuardTests
{
    private const string DataFolder = @"C:\Users\Example\AppData\Local\GAME HUB";

    [Theory]
    [InlineData(DataFolder)]
    [InlineData(@"C:\Users\Example\AppData\Local\GAME HUB\")]
    [InlineData(@"c:\users\example\appdata\local\game hub")]
    [InlineData(@"C:\Users\Example\AppData\Local\GAME HUB\logs")]
    [InlineData(@"C:\Users\Example\AppData\Local\GAME HUB\tmp\export")]
    public void IsSameOrInside_RejectsDataFolderAndDescendants(string candidate)
    {
        Assert.True(DiagnosticsDestinationGuard.IsSameOrInside(candidate, DataFolder));
    }

    [Theory]
    [InlineData(@"C:\Users\Example\Documents")]
    [InlineData(@"C:\Users\Example\AppData\Local\GAME HUB2")]
    [InlineData(@"C:\Users\Example\AppData\Local")]
    [InlineData(@"D:\Exports\GAME HUB")]
    public void IsSameOrInside_AcceptsOtherFolders(string candidate)
    {
        Assert.False(DiagnosticsDestinationGuard.IsSameOrInside(candidate, DataFolder));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsSameOrInside_RejectsBlankCandidate(string? candidate)
    {
        Assert.False(DiagnosticsDestinationGuard.IsSameOrInside(candidate, DataFolder));
    }

    [Fact]
    public void IsSameOrInside_HandlesTrailingSeparatorOnDataFolder()
    {
        Assert.True(DiagnosticsDestinationGuard.IsSameOrInside(
            @"C:\Users\Example\AppData\Local\GAME HUB\logs",
            @"C:\Users\Example\AppData\Local\GAME HUB\"));

        Assert.False(DiagnosticsDestinationGuard.IsSameOrInside(
            @"C:\Users\Example\AppData\Local\GAME HUB2",
            @"C:\Users\Example\AppData\Local\GAME HUB\"));
    }
}
