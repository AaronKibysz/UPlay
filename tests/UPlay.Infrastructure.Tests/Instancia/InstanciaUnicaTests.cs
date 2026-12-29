using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UPlay.Infrastructure.Instancia;
using Xunit;

namespace UPlay.Infrastructure.Tests.Instancia;

public sealed class InstanciaUnicaTests
{
    private const string FakeSid = "S-1-5-21-1111111111-2222222222-3333333333-1001";
    private const string MutexPrefix = @"Local\UPlay.GameHub.";
    private const string HelperEnvironmentVariable = "UPLAY_INSTANCIA_UNICA_HELPER";
    private const string HelperSidEnvironmentVariable = "UPLAY_INSTANCIA_UNICA_SID";
    private const string HelperMarkerEnvironmentVariable = "UPLAY_INSTANCIA_UNICA_MARKER";
    private const int ChildTimeoutMilliseconds = 60_000;

    [Fact]
    public void DeriveMutexName_UsesLocalNamespaceAndSha256OfSid()
    {
        var expectedHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(FakeSid))).ToLowerInvariant();

        var name = MutexInstanceCoordinator.DeriveMutexName(FakeSid);

        Assert.Equal(MutexPrefix + expectedHash, name);
    }

    [Fact]
    public void DeriveMutexName_IsStableAndDoesNotContainSid()
    {
        var first = MutexInstanceCoordinator.DeriveMutexName(FakeSid);
        var second = MutexInstanceCoordinator.DeriveMutexName(FakeSid);

        Assert.Equal(first, second);
        Assert.DoesNotContain(FakeSid, first);

        var hashPart = first[MutexPrefix.Length..];
        Assert.Equal(64, hashPart.Length);
        Assert.Matches("^[0-9a-f]{64}$", hashPart);
    }

    [Fact]
    public void DeriveMutexName_DifferentSidsProduceDifferentNames()
    {
        const string otherSid = "S-1-5-21-1111111111-2222222222-3333333333-1002";

        Assert.NotEqual(
            MutexInstanceCoordinator.DeriveMutexName(FakeSid),
            MutexInstanceCoordinator.DeriveMutexName(otherSid));
    }

    [Fact]
    public void ConstructorWithSid_UsesDerivedName()
    {
        using var coordinator = new MutexInstanceCoordinator(FakeSid);

        Assert.Equal(MutexInstanceCoordinator.DeriveMutexName(FakeSid), coordinator.MutexName);
        Assert.DoesNotContain(FakeSid, coordinator.MutexName);
    }

    [Fact]
    public void Dispose_CanBeCalledMultipleTimesAfterAcquiring()
    {
        var coordinator = new MutexInstanceCoordinator(FakeSid);
        Assert.True(coordinator.TryBecomePrimary());

        coordinator.Dispose();
        coordinator.Dispose();
    }

    [Fact]
    public void Dispose_AfterFailedAcquisition_IsSafe()
    {
        using var primary = new MutexInstanceCoordinator(FakeSid);
        Assert.True(primary.TryBecomePrimary());

        Exception? secondaryFailure = null;
        var secondaryThread = new Thread(() =>
        {
            try
            {
                using var secondary = new MutexInstanceCoordinator(FakeSid);
                Assert.False(secondary.TryBecomePrimary());
                secondary.Dispose();
            }
            catch (Exception exception)
            {
                secondaryFailure = exception;
            }
        });

        secondaryThread.Start();
        Assert.True(secondaryThread.Join(TimeSpan.FromSeconds(10)));
        Assert.Null(secondaryFailure);
    }

    [Fact]
    public void Dispose_ReleasesMutexForNextInstance()
    {
        var first = new MutexInstanceCoordinator(FakeSid);
        Assert.True(first.TryBecomePrimary());
        first.Dispose();

        using var second = new MutexInstanceCoordinator(FakeSid);
        Assert.True(second.TryBecomePrimary());
    }

    [Fact]
    public void Dispose_FromAnotherThread_ReleasesMutexForNextInstance()
    {
        var testSid = $"S-1-5-21-{Guid.NewGuid():N}";
        var primary = new MutexInstanceCoordinator(testSid);
        Assert.True(primary.TryBecomePrimary());

        var disposeThread = new Thread(primary.Dispose);
        disposeThread.Start();
        Assert.True(disposeThread.Join(TimeSpan.FromSeconds(10)));

        using var next = new MutexInstanceCoordinator(testSid);
        Assert.True(next.TryBecomePrimary());
    }

    [Fact]
    public void TryBecomePrimary_AfterDispose_ThrowsObjectDisposedException()
    {
        var coordinator = new MutexInstanceCoordinator(FakeSid);
        coordinator.Dispose();

        Assert.Throws<ObjectDisposedException>(() => coordinator.TryBecomePrimary());
    }

    [Fact]
    public void SecondProcess_CannotBecomePrimary()
    {
        var testSid = $"S-1-5-21-{Guid.NewGuid():N}";
        using var primary = new MutexInstanceCoordinator(testSid);
        Assert.True(primary.TryBecomePrimary());

        var markerPath = Path.Combine(Path.GetTempPath(), $"uplay-mutex-{Guid.NewGuid():N}.marker");
        try
        {
            var result = RunHelperProcess(testSid, markerPath);

            Assert.True(
                result.ExitCode == 0,
                $"El proceso auxiliar terminó con código {result.ExitCode}.{Environment.NewLine}" +
                $"Salida:{Environment.NewLine}{result.StandardOutput}{Environment.NewLine}" +
                $"Error:{Environment.NewLine}{result.StandardError}");
            Assert.True(
                File.Exists(markerPath),
                $"El proceso auxiliar no creó el marcador. Salida:{Environment.NewLine}{result.StandardOutput}");
            Assert.Equal("acquired=false", File.ReadAllText(markerPath));
        }
        finally
        {
            if (File.Exists(markerPath))
            {
                File.Delete(markerPath);
            }
        }
    }

    [Fact]
    public void SecondProcess_HelperTriesToBecomePrimary()
    {
        if (Environment.GetEnvironmentVariable(HelperEnvironmentVariable) != "1")
        {
            return;
        }

        var sid = Environment.GetEnvironmentVariable(HelperSidEnvironmentVariable);
        Assert.False(string.IsNullOrWhiteSpace(sid), "El proceso auxiliar no recibió el SID de prueba.");

        var markerPath = Environment.GetEnvironmentVariable(HelperMarkerEnvironmentVariable);
        Assert.False(string.IsNullOrWhiteSpace(markerPath), "El proceso auxiliar no recibió la ruta del marcador.");

        using var coordinator = new MutexInstanceCoordinator(sid!);
        Assert.False(coordinator.TryBecomePrimary());
        coordinator.Dispose();
        File.WriteAllText(markerPath!, "acquired=false");
    }

    private static HelperProcessResult RunHelperProcess(string sid, string markerPath)
    {
        var helperFilter = $"{typeof(InstanciaUnicaTests).FullName}.{nameof(SecondProcess_HelperTriesToBecomePrimary)}";
        var testAssemblyPath = Assembly.GetExecutingAssembly().Location;
        var testDirectory = Path.GetDirectoryName(testAssemblyPath)
            ?? throw new InvalidOperationException("No se encontró la carpeta del ensamblado de pruebas.");
        var appHostPath = Path.ChangeExtension(testAssemblyPath, ".exe");

        var startInfo = new ProcessStartInfo
        {
            WorkingDirectory = testDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        if (File.Exists(appHostPath))
        {
            startInfo.FileName = appHostPath;
        }
        else
        {
            startInfo.FileName = "dotnet";
            startInfo.ArgumentList.Add("exec");
            startInfo.ArgumentList.Add(testAssemblyPath);
        }

        // El punto de entrada generado por xUnit v3 usa el runner nativo (sin --server ni
        // --internal-msbuild-node), cuyos filtros son -method / -class.
        startInfo.ArgumentList.Add("-method");
        startInfo.ArgumentList.Add(helperFilter);
        startInfo.Environment[HelperEnvironmentVariable] = "1";
        startInfo.Environment[HelperSidEnvironmentVariable] = sid;
        startInfo.Environment[HelperMarkerEnvironmentVariable] = markerPath;
        startInfo.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        startInfo.Environment["TESTINGPLATFORM_TELEMETRY_OPTOUT"] = "1";

        using var process = new Process { StartInfo = startInfo };
        Assert.True(process.Start(), "No se pudo iniciar el proceso auxiliar.");

        var standardOutput = process.StandardOutput.ReadToEndAsync();
        var standardError = process.StandardError.ReadToEndAsync();

        if (!process.WaitForExit(ChildTimeoutMilliseconds))
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            throw new TimeoutException(
                $"El proceso auxiliar no terminó en {ChildTimeoutMilliseconds} ms.");
        }

        return new HelperProcessResult(
            process.ExitCode,
            standardOutput.GetAwaiter().GetResult(),
            standardError.GetAwaiter().GetResult());
    }

    private sealed record HelperProcessResult(int ExitCode, string StandardOutput, string StandardError);
}
