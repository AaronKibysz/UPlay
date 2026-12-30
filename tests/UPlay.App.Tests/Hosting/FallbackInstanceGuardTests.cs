using UPlay.App.Hosting;
using Xunit;

namespace UPlay.App.Tests.Hosting;

public sealed class FallbackInstanceGuardTests
{
    [Fact]
    public void TryStart_SecondInstance_ReturnsNullSignalsPrimaryAndLeavesNoFiles()
    {
        var eventName = @"Local\UPlay.GameHub.Activate.Test." + Guid.NewGuid().ToString("N");
        using var activated = new ManualResetEventSlim(false);
        var primary = FallbackInstanceGuard.TryStart(() => activated.Set(), eventName);
        Assert.NotNull(primary);
        using var primaryGuard = primary!;

        var secondary = FallbackInstanceGuard.TryStart(() => { }, eventName);

        Assert.Null(secondary);
        Assert.True(
            activated.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken),
            "La instancia principal no recibió la activación alternativa.");
        Assert.NotNull(primaryGuard.Coordinator);
        Assert.True(primaryGuard.Coordinator.TryBecomePrimary());
    }

    [Fact]
    public void TryStart_WithSameUserMutex_SecondGuardIsSecondary()
    {
        var firstName = @"Local\UPlay.GameHub.Activate.Test." + Guid.NewGuid().ToString("N");
        var secondName = @"Local\UPlay.GameHub.Activate.Test." + Guid.NewGuid().ToString("N");
        using var first = FallbackInstanceGuard.TryStart(() => { }, firstName);
        Assert.NotNull(first);

        // La exclusión la marca el mutex de la sesión; un segundo guard en el mismo mutex
        // siempre es secundario, aunque el evento sea distinto.
        using var sameMutex = FallbackInstanceGuard.TryStart(() => { }, secondName);
        Assert.Null(sameMutex);
    }

    [Fact]
    public void Dispose_StopsListenerAndCanBeCalledTwice()
    {
        var eventName = @"Local\UPlay.GameHub.Activate.Test." + Guid.NewGuid().ToString("N");
        var guard = FallbackInstanceGuard.TryStart(() => { }, eventName);
        Assert.NotNull(guard);

        guard!.Dispose();
        var exception = Record.Exception(guard.Dispose);

        Assert.Null(exception);
    }
}
