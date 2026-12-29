using UPlay.Application.Arranque;
using UPlay.Application.Puertos;
using Xunit;

namespace UPlay.Application.Tests.Arranque;

public sealed class DataFolderDecisionTests
{
    private const string SamplePath = @"C:\datos-de-prueba\GAME HUB";

    private static readonly FirstRunRecord SampleRecord = new(
        new DateTimeOffset(2026, 12, 26, 10, 15, 3, TimeSpan.Zero),
        SamplePath);

    [Fact]
    public void Decide_MissingFolderWithoutRecord_ReturnsCreateNew()
    {
        var action = DataFolderDecision.Decide(
            folderExists: false,
            record: null,
            recordUnavailable: false);

        Assert.Equal(DataFolderAction.CreateNew, action);
    }

    [Fact]
    public void Decide_MissingFolderWithRecord_ReturnsAskUser()
    {
        var action = DataFolderDecision.Decide(
            folderExists: false,
            record: SampleRecord,
            recordUnavailable: false);

        Assert.Equal(DataFolderAction.AskUser, action);
    }

    [Fact]
    public void Decide_MissingFolderWithUnreadableRecord_ReturnsAskUser()
    {
        var action = DataFolderDecision.Decide(
            folderExists: false,
            record: null,
            recordUnavailable: true);

        Assert.Equal(DataFolderAction.AskUser, action);
    }

    [Fact]
    public void Decide_MissingFolderWithUnreadableRecordAndRecordValue_ReturnsAskUser()
    {
        var action = DataFolderDecision.Decide(
            folderExists: false,
            record: SampleRecord,
            recordUnavailable: true);

        Assert.Equal(DataFolderAction.AskUser, action);
    }

    [Fact]
    public void Decide_ExistingFolderWithoutRecord_ReturnsReady()
    {
        var action = DataFolderDecision.Decide(
            folderExists: true,
            record: null,
            recordUnavailable: false);

        Assert.Equal(DataFolderAction.Ready, action);
    }

    [Fact]
    public void Decide_ExistingFolderWithRecord_ReturnsReady()
    {
        var action = DataFolderDecision.Decide(
            folderExists: true,
            record: SampleRecord,
            recordUnavailable: false);

        Assert.Equal(DataFolderAction.Ready, action);
    }

    [Fact]
    public void Decide_ExistingFolderWithUnreadableRecord_ReturnsReady()
    {
        var action = DataFolderDecision.Decide(
            folderExists: true,
            record: null,
            recordUnavailable: true);

        Assert.Equal(DataFolderAction.Ready, action);
    }
}
