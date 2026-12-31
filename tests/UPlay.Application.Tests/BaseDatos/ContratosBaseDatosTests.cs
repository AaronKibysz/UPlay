using UPlay.Application.BaseDatos;
using UPlay.Application.Credenciales;
using Xunit;

namespace UPlay.Application.Tests.BaseDatos;

public sealed class ContratosBaseDatosTests
{
    [Fact]
    public void DatabaseProblem_HasExpectedDomainValues()
    {
        string[] expected =
        [
            "None", "Missing", "Corrupt", "Truncated", "UnknownFormat", "UnknownVersion",
            "OlderVersionWithoutMigration", "FutureVersion", "MigrationFailed", "BackupFailed",
            "Locked", "AccessDenied", "DiskFullOrIoError", "FolderNotWritable",
            "WritableRequiredForMigration", "PreserveDamagedFailed", "RestoreFailed",
            "IntegrityFailureDuringUse", "Unknown"
        ];

        Assert.Equal(expected, Enum.GetNames<DatabaseProblem>());
    }

    [Fact]
    public void DatabaseAccessMode_HasReadWriteAndReadOnly()
    {
        Assert.Equal(
            ["ReadWrite", "ReadOnly"],
            Enum.GetNames<DatabaseAccessMode>());
    }

    [Fact]
    public void DatabaseRecoveryAction_HasRestoreAndCreate()
    {
        Assert.Equal(
            ["RestoreLatestValidBackup", "CreateNewEmpty"],
            Enum.GetNames<DatabaseRecoveryAction>());
    }

    [Fact]
    public void DatabaseRecoveryOffer_WithNullBackup_IsAllowed()
    {
        var offer = new DatabaseRecoveryOffer(
            DatabaseRecoveryKind.MissingWithCopies,
            HasValidBackup: false,
            LatestValidBackup: null,
            CanCreateNewEmpty: true);

        Assert.False(offer.HasValidBackup);
        Assert.Null(offer.LatestValidBackup);
        Assert.True(offer.CanCreateNewEmpty);
    }

    [Fact]
    public void DatabaseRecoveryOffer_WithValidBackup_CarriesInfo()
    {
        var backup = new DatabaseBackupInfo(
            "pre-migration-v1-to-v2-20261231T101500000Z-abcd1234.db",
            DateTimeOffset.Parse("2026-12-31T10:15:00Z"),
            1,
            4096);

        var offer = new DatabaseRecoveryOffer(
            DatabaseRecoveryKind.DamagedFile,
            HasValidBackup: true,
            LatestValidBackup: backup,
            CanCreateNewEmpty: false);

        Assert.Equal(backup, offer.LatestValidBackup);
        Assert.Equal(1, offer.LatestValidBackup!.SchemaVersion);
    }

    [Fact]
    public void DatabaseRecoveryResult_RecordsPreservationAndRestoreFlags()
    {
        var result = new DatabaseRecoveryResult(
            Succeeded: true,
            Problem: DatabaseProblem.None,
            DamagedPreserved: true,
            RestoredFromBackup: true);

        Assert.True(result.Succeeded);
        Assert.Equal(DatabaseProblem.None, result.Problem);
        Assert.True(result.DamagedPreserved);
        Assert.True(result.RestoredFromBackup);
    }

    [Fact]
    public void DatabaseBlocked_CanRetry_IsStored()
    {
        var blocked = new DatabaseBlocked(DatabaseProblem.BackupFailed, CanRetry: true);

        Assert.Equal(DatabaseProblem.BackupFailed, blocked.Problem);
        Assert.True(blocked.CanRetry);
    }

    [Fact]
    public void DatabaseOpened_ExposesInfoAndSession()
    {
        var info = new DatabaseSessionInfo(DatabaseAccessMode.ReadOnly, 1, CreatedNew: false);
        var session = new StubDatabaseSession(info);
        var opened = new DatabaseOpened(info, session);

        Assert.Same(info, opened.Info);
        Assert.Same(session, opened.Session);
    }

    [Fact]
    public void Contracts_LiveInApplicationAssembly_WithoutForbiddenReferences()
    {
        var assembly = typeof(IDatabaseBootstrapper).Assembly;
        var referenced = assembly.GetReferencedAssemblies()
            .Select(name => name.Name ?? string.Empty)
            .ToList();

        Assert.DoesNotContain(referenced, name =>
            name.Contains("EntityFrameworkCore", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("ProtectedData", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Microsoft.UI", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("UPlay.Infrastructure", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("UPlay.App", StringComparison.OrdinalIgnoreCase));
    }

    private sealed class StubDatabaseSession(DatabaseSessionInfo info) : IDatabaseSession
    {
        public DatabaseSessionInfo Info { get; } = info;

        public bool WritesAllowed => false;

        public DatabaseProblem Health => DatabaseProblem.None;

        public event Action<DatabaseIntegrityFailure>? IntegrityFailureDetected
        {
            add { }
            remove { }
        }

        public Task<IDatabaseWriteScope> AcquireWriteAsync(CancellationToken ct) =>
            Task.FromException<IDatabaseWriteScope>(
                new NotSupportedException("Stub does not support writes."));

        public Task<bool> VerifyIntegrityAsync(CancellationToken ct) => Task.FromResult(true);

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
