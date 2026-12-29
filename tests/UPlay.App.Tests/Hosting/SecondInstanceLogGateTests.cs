using UPlay.App.Hosting;
using Xunit;

namespace UPlay.App.Tests.Hosting;

public sealed class SecondInstanceLogGateTests
{
    [Fact]
    public void RegisterDetection_BeforeReady_IsQueuedAndLoggedOnceWhenReady()
    {
        var gate = new SecondInstanceLogGate();

        Assert.False(gate.RegisterDetection());
        Assert.False(gate.RegisterDetection());
        Assert.True(gate.MarkReady());
        Assert.False(gate.MarkReady());
    }

    [Fact]
    public void RegisterDetection_AfterReady_LogsImmediatelyForEachDetection()
    {
        var gate = new SecondInstanceLogGate();

        Assert.False(gate.MarkReady());
        Assert.True(gate.RegisterDetection());
        Assert.True(gate.RegisterDetection());
    }

    [Fact]
    public void MarkReady_WithoutPendingDetection_DoesNotLog()
    {
        var gate = new SecondInstanceLogGate();

        Assert.False(gate.MarkReady());
    }

    [Fact]
    public void RegisterDetection_BeforeReadyThenAgainAfter_LogsBoth()
    {
        var gate = new SecondInstanceLogGate();

        Assert.False(gate.RegisterDetection());
        Assert.True(gate.MarkReady());
        Assert.True(gate.RegisterDetection());
    }
}
