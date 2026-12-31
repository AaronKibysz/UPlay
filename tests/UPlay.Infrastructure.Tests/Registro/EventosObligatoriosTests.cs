using System.Globalization;
using UPlay.Application.Eventos;
using UPlay.Application.Puertos;
using UPlay.Infrastructure.Registro;
using UPlay.Infrastructure.Seguridad;
using Xunit;

namespace UPlay.Infrastructure.Tests.Registro;

public sealed class EventosObligatoriosTests
{
    [Theory]
    [InlineData(AppEventCode.AppStart, AppLogLevel.Info, "INFO", "APP_START")]
    [InlineData(AppEventCode.AppStop, AppLogLevel.Info, "INFO", "APP_STOP")]
    [InlineData(AppEventCode.ConfigCorrupt, AppLogLevel.Warning, "WARN", "CONFIG_CORRUPT")]
    [InlineData(AppEventCode.ConfigBackup, AppLogLevel.Info, "INFO", "CONFIG_BACKUP")]
    [InlineData(AppEventCode.UnhandledException, AppLogLevel.Error, "ERROR", "UNHANDLED_EXCEPTION")]
    [InlineData(AppEventCode.LogRotation, AppLogLevel.Info, "INFO", "LOG_ROTATION")]
    [InlineData(AppEventCode.SecondInstance, AppLogLevel.Info, "INFO", "SECOND_INSTANCE")]
    [InlineData(AppEventCode.DiagnosticsExport, AppLogLevel.Info, "INFO", "DIAG_EXPORT")]
    [InlineData(AppEventCode.DatabaseCreated, AppLogLevel.Info, "INFO", "DATABASE_CREATED")]
    [InlineData(AppEventCode.DatabaseOpened, AppLogLevel.Info, "INFO", "DATABASE_OPENED")]
    [InlineData(AppEventCode.DatabaseOpenedReadOnly, AppLogLevel.Info, "INFO", "DATABASE_OPENED_READONLY")]
    [InlineData(AppEventCode.DatabaseMigrationStarted, AppLogLevel.Info, "INFO", "DATABASE_MIGRATION_STARTED")]
    [InlineData(AppEventCode.DatabaseMigrationCompleted, AppLogLevel.Info, "INFO", "DATABASE_MIGRATION_COMPLETED")]
    [InlineData(AppEventCode.DatabaseMigrationFailed, AppLogLevel.Error, "ERROR", "DATABASE_MIGRATION_FAILED")]
    [InlineData(AppEventCode.DatabaseBackupFailed, AppLogLevel.Error, "ERROR", "DATABASE_BACKUP_FAILED")]
    [InlineData(AppEventCode.DatabaseBackupCreated, AppLogLevel.Info, "INFO", "DATABASE_BACKUP_CREATED")]
    [InlineData(AppEventCode.DatabaseOpenFailed, AppLogLevel.Error, "ERROR", "DATABASE_OPEN_FAILED")]
    [InlineData(AppEventCode.DatabaseCorrupt, AppLogLevel.Error, "ERROR", "DATABASE_CORRUPT")]
    [InlineData(AppEventCode.DatabaseFutureVersion, AppLogLevel.Warning, "WARN", "DATABASE_FUTURE_VERSION")]
    [InlineData(AppEventCode.DatabaseLocked, AppLogLevel.Warning, "WARN", "DATABASE_LOCKED")]
    [InlineData(AppEventCode.DatabaseLockTimeout, AppLogLevel.Warning, "WARN", "DATABASE_LOCK_TIMEOUT")]
    [InlineData(AppEventCode.DatabaseIntegrityFailure, AppLogLevel.Error, "ERROR", "DATABASE_INTEGRITY_FAILURE")]
    [InlineData(AppEventCode.DatabaseDamagedPreserved, AppLogLevel.Warning, "WARN", "DATABASE_DAMAGED_PRESERVED")]
    [InlineData(AppEventCode.DatabaseRecoveryStarted, AppLogLevel.Info, "INFO", "DATABASE_RECOVERY_STARTED")]
    [InlineData(AppEventCode.DatabaseRecoveryCompleted, AppLogLevel.Info, "INFO", "DATABASE_RECOVERY_COMPLETED")]
    [InlineData(AppEventCode.DatabaseRecoveryFailed, AppLogLevel.Error, "ERROR", "DATABASE_RECOVERY_FAILED")]
    [InlineData(AppEventCode.DatabaseWriteFailed, AppLogLevel.Error, "ERROR", "DATABASE_WRITE_FAILED")]
    [InlineData(AppEventCode.CredentialUnreadable, AppLogLevel.Warning, "WARN", "CREDENTIAL_UNREADABLE")]
    public async Task Write_RequiredEvent_WritesLevelUtcAndSequence(
        AppEventCode code,
        AppLogLevel level,
        string expectedLevelText,
        string expectedCodeText)
    {
        using var temp = new TempLogDirectory();
        await using var writer = new LogWriter(temp.LogsPath, new RegexSecretRedactor());

        writer.Write(level, code, $"evento {expectedCodeText}");
        await writer.FlushAsync();

        var line = Assert.Single(await SharedLogFileReader.ReadAllLinesAsync(writer.ActiveLogPath));
        var parts = line.Split('|', 5);

        Assert.Equal(5, parts.Length);
        Assert.Matches("^[0-9]{10}$", parts[0]);
        Assert.Equal(1L, long.Parse(parts[0], CultureInfo.InvariantCulture));
        Assert.EndsWith("Z", parts[1]);
        Assert.True(
            DateTimeOffset.TryParseExact(
                parts[1],
                "yyyy-MM-dd'T'HH:mm:ss.fff'Z'",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var timestamp),
            $"Marca temporal con formato inesperado: {parts[1]}");
        Assert.Equal(TimeSpan.Zero, timestamp.Offset);
        Assert.Equal(expectedLevelText, parts[2]);
        Assert.Equal(expectedCodeText, parts[3]);
        Assert.Equal($"evento {expectedCodeText}", parts[4]);
    }

    [Fact]
    public void AppEventCode_HasExpectedCodesAndNoLogWriteFailure()
    {
        var names = Enum.GetNames<AppEventCode>();

        Assert.Equal(28, names.Length);
        Assert.Equal(28, names.Distinct(StringComparer.Ordinal).Count());
        Assert.DoesNotContain("LogWriteFailure", names);
    }

    [Fact]
    public async Task Write_WhenDiskFails_DoesNotThrowAndRecordsFailureInMemory()
    {
        using var temp = new TempLogDirectory(createLogsDirectory: false);
        File.WriteAllText(temp.LogsPath, "no es una carpeta");
        var writer = new LogWriter(temp.LogsPath, new RegexSecretRedactor());
        Exception? eventFailure = null;
        writer.WriteFailed += exception => eventFailure = exception;

        var thrown = Record.Exception(() =>
            writer.Write(AppLogLevel.Info, AppEventCode.AppStart, "inicio"));

        Assert.Null(thrown);
        await writer.FlushAsync();
        await writer.DisposeAsync();

        Assert.True(writer.HasWriteFailure);
        Assert.NotNull(writer.LastWriteFailure);
        Assert.NotNull(eventFailure);
        Assert.False(File.Exists(Path.Combine(temp.LogsPath, LogWriter.ActiveFileName)));

        foreach (var file in Directory.EnumerateFiles(temp.Root, "*", SearchOption.AllDirectories))
        {
            var content = await SharedLogFileReader.ReadAllTextAsync(file);
            Assert.DoesNotContain("LOG_WRITE_FAILURE", content);
        }
    }

    [Fact]
    public async Task Write_WithSecretsInMessageAndException_RedactsBeforeWriting()
    {
        using var temp = new TempLogDirectory();
        await using var writer = new LogWriter(temp.LogsPath, new RegexSecretRedactor());
        const string fakeHexApiKey = "0123456789ABCDEF0123456789ABCDEF";
        const string fakeBearerToken = "ficticio-token-123";

        writer.Write(
            AppLogLevel.Error,
            AppEventCode.UnhandledException,
            $"fallo api_key={fakeHexApiKey}",
            new InvalidOperationException($"cabecera Bearer {fakeBearerToken}"));
        await writer.FlushAsync();

        var content = await SharedLogFileReader.ReadAllTextAsync(writer.ActiveLogPath);

        Assert.DoesNotContain(fakeHexApiKey, content);
        Assert.DoesNotContain(fakeBearerToken, content);
        Assert.Contains("[REDACTADO]", content);
    }
}
