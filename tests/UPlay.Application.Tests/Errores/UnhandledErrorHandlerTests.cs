using System.Reflection;
using UPlay.Application.Errores;
using UPlay.Application.Eventos;
using UPlay.Application.Puertos;
using UPlay.Application.Textos;
using Xunit;

namespace UPlay.Application.Tests.Errores;

public sealed class UnhandledErrorHandlerTests
{
    private const string FakeSecret = "0123456789ABCDEF0123456789ABCDEF";

    [Fact]
    public void Handle_ThrownException_LogsUnhandledExceptionAndOffersTwoOptions()
    {
        var log = new RecordingAppLog();
        var handler = new UnhandledErrorHandler(log, new FakeSecretRedactor());

        var exception = CaptureThrownException("fallo controlado de prueba");
        var decision = handler.Handle(exception);

        var entry = Assert.Single(log.Entries);
        Assert.Equal(AppLogLevel.Error, entry.Level);
        Assert.Equal(AppEventCode.UnhandledException, entry.Code);
        Assert.Contains(nameof(InvalidOperationException), entry.Message);
        Assert.Contains("fallo controlado de prueba", entry.Message);
        Assert.Contains(nameof(UnhandledErrorHandlerTests), entry.Message);
        Assert.Null(entry.Exception);
        Assert.Equal(entry.Message, decision.Detail);

        Assert.Equal(UiText.Errors.Title, decision.Title);
        Assert.Equal(UiText.Errors.Message, decision.Message);
        AssertTwoOptions(decision);

        Assert.False(decision.LogWriteFailed);
        Assert.Null(decision.LogFailureDetail);
    }

    [Fact]
    public void Handle_ExceptionWithoutStackTrace_StillLogsTypeAndMessage()
    {
        var log = new RecordingAppLog();
        var handler = new UnhandledErrorHandler(log, new FakeSecretRedactor());

        var decision = handler.Handle(new InvalidOperationException("excepción sin pila"));

        var entry = Assert.Single(log.Entries);
        Assert.Equal(AppLogLevel.Error, entry.Level);
        Assert.Equal(AppEventCode.UnhandledException, entry.Code);
        Assert.Contains(nameof(InvalidOperationException), entry.Message);
        Assert.Contains("excepción sin pila", entry.Message);
        Assert.Equal(entry.Message, decision.Detail);
        Assert.False(decision.LogWriteFailed);
    }

    [Fact]
    public void Handle_ExceptionWithSecret_RedactsLogEntryAndDecisionDetail()
    {
        var log = new RecordingAppLog();
        var handler = new UnhandledErrorHandler(log, new FakeSecretRedactor());

        var exception = CaptureThrownException($"api_key={FakeSecret}");
        var decision = handler.Handle(exception);

        var entry = Assert.Single(log.Entries);
        Assert.DoesNotContain(FakeSecret, entry.Message);
        Assert.Contains("[REDACTADO]", entry.Message);
        Assert.DoesNotContain(FakeSecret, decision.Detail);
        Assert.Contains("[REDACTADO]", decision.Detail);
    }

    [Fact]
    public void Handle_WhenLogWriteThrows_DoesNotThrowAndReturnsLogFailureDetail()
    {
        var failure = new IOException(@"No se puede escribir en C:\Usuarios\Prueba\AppData\Local\GAME HUB\logs\gamehub-000001.log");
        var log = new ThrowingAppLog(failure);
        var handler = new UnhandledErrorHandler(log, new FakeSecretRedactor());

        var decision = handler.Handle(new InvalidOperationException($"fallo api_key={FakeSecret}"));

        var attempt = Assert.Single(log.Attempts);
        Assert.Equal(AppLogLevel.Error, attempt.Level);
        Assert.Equal(AppEventCode.UnhandledException, attempt.Code);

        Assert.True(decision.LogWriteFailed);
        Assert.Equal(nameof(IOException), decision.LogFailureDetail);
        Assert.DoesNotContain("Prueba", decision.LogFailureDetail ?? string.Empty);
        Assert.DoesNotContain(FakeSecret, decision.LogFailureDetail ?? string.Empty);
        Assert.DoesNotContain(FakeSecret, decision.Detail);
        Assert.Contains("[REDACTADO]", decision.Detail);
        AssertTwoOptions(decision);
    }

    [Fact]
    public void Handle_WhenRedactorThrows_DoesNotThrowAndNeverReturnsRawText()
    {
        var log = new RecordingAppLog();
        var handler = new UnhandledErrorHandler(log, new ThrowingSecretRedactor());

        var decision = handler.Handle(new InvalidOperationException($"api_key={FakeSecret}"));

        var entry = Assert.Single(log.Entries);
        Assert.Equal("[REDACTADO]", entry.Message);
        Assert.Equal("[REDACTADO]", decision.Detail);
        Assert.DoesNotContain(FakeSecret, entry.Message);
        Assert.DoesNotContain(FakeSecret, decision.Detail);
    }

    [Fact]
    public void Handle_NullException_ThrowsArgumentNullExceptionWithoutWritingLog()
    {
        var log = new RecordingAppLog();
        var handler = new UnhandledErrorHandler(log, new FakeSecretRedactor());

        Assert.Throws<ArgumentNullException>(() => handler.Handle(null!));
        Assert.Empty(log.Entries);
    }

    [Fact]
    public void Constructor_NullDependencies_ThrowArgumentNullException()
    {
        var log = new RecordingAppLog();
        var redactor = new FakeSecretRedactor();

        Assert.Throws<ArgumentNullException>(() => new UnhandledErrorHandler(null!, redactor));
        Assert.Throws<ArgumentNullException>(() => new UnhandledErrorHandler(log, null!));
    }

    [Fact]
    public void Handler_DoesNotDependOnConfigStore()
    {
        var constructorTypes = typeof(UnhandledErrorHandler)
            .GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .SelectMany(constructor => constructor.GetParameters())
            .Select(parameter => parameter.ParameterType)
            .ToList();

        Assert.Contains(typeof(IAppLog), constructorTypes);
        Assert.Contains(typeof(ISecretRedactor), constructorTypes);
        Assert.DoesNotContain(typeof(IConfigStore), constructorTypes);

        var fieldTypes = typeof(UnhandledErrorHandler)
            .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Select(field => field.FieldType)
            .ToList();

        Assert.DoesNotContain(typeof(IConfigStore), fieldTypes);
    }

    private static void AssertTwoOptions(ErrorDecision decision)
    {
        Assert.Collection(
            decision.Options,
            export =>
            {
                Assert.Equal(ErrorOptionKind.ExportDiagnostics, export.Kind);
                Assert.Equal(UiText.Diagnostics.Action, export.Label);
            },
            continueOption =>
            {
                Assert.Equal(ErrorOptionKind.Continue, continueOption.Kind);
                Assert.Equal(UiText.Errors.OptionContinue, continueOption.Label);
            });
    }

    private static Exception CaptureThrownException(string message)
    {
        try
        {
            throw new InvalidOperationException(message);
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    private sealed class RecordingAppLog : IAppLog
    {
        public List<RecordedEntry> Entries { get; } = [];

        public void Write(AppLogLevel level, AppEventCode code, string message, Exception? exception = null)
        {
            Entries.Add(new RecordedEntry(level, code, message, exception));
        }
    }

    private sealed record RecordedEntry(
        AppLogLevel Level,
        AppEventCode Code,
        string Message,
        Exception? Exception);

    private sealed class ThrowingAppLog(Exception failure) : IAppLog
    {
        public List<(AppLogLevel Level, AppEventCode Code)> Attempts { get; } = [];

        public void Write(AppLogLevel level, AppEventCode code, string message, Exception? exception = null)
        {
            Attempts.Add((level, code));
            throw failure;
        }
    }

    private sealed class FakeSecretRedactor : ISecretRedactor
    {
        public string Redact(string text) =>
            text.Replace(FakeSecret, "[REDACTADO]", StringComparison.Ordinal);
    }

    private sealed class ThrowingSecretRedactor : ISecretRedactor
    {
        public string Redact(string text) => throw new InvalidOperationException("fallo de redacción");
    }
}
