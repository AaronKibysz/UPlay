using System.IO;
using System.Reflection;
using UPlay.Infrastructure.BaseDatos;
using Xunit;

namespace UPlay.Infrastructure.Tests.BaseDatos.TestSupport;

public sealed class DatabaseFileOperationsTests : IDisposable
{
    private readonly string _root;
    private readonly DatabaseFileOperations _operations;

    public DatabaseFileOperationsTests()
    {
        _root = Path.Combine(Path.GetTempPath(), $"GAMEHUB-Tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_root);
        _operations = new DatabaseFileOperations(_root);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void Resolve_RejectsAbsoluteAndEscapingPaths()
    {
        Assert.Throws<ArgumentException>(() => _operations.GetFullPath(@"..\fuera.db"));
        Assert.Throws<ArgumentException>(() => _operations.GetFullPath("sub/../../fuera.db"));
        Assert.Throws<ArgumentException>(() => _operations.GetFullPath(Path.Combine(_root, "absoluto.db")));
        Assert.Throws<ArgumentException>(() => _operations.GetFullPath(""));
        Assert.Throws<ArgumentException>(() => _operations.GetFullPath("   "));
    }

    [Fact]
    public void FileOperations_StayInsideDataFolder()
    {
        _operations.CreateDirectory("backups");

        using (var stream = _operations.Open(@"backups\origen.db", FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            stream.Write([1, 2, 3, 4]);
        }

        Assert.True(_operations.FileExists(@"backups\origen.db"));
        Assert.Equal(4, _operations.GetFileSize(@"backups\origen.db"));
        Assert.Equal([], _operations.EnumerateFiles("no-existe"));

        _operations.CopyFile(@"backups\origen.db", @"backups\copia.db");
        Assert.True(_operations.FileExists(@"backups\copia.db"));
        Assert.Throws<IOException>(() => _operations.CopyFile(@"backups\origen.db", @"backups\copia.db"));

        _operations.MoveFile(@"backups\copia.db", @"backups\movida.db");
        Assert.False(_operations.FileExists(@"backups\copia.db"));
        Assert.True(_operations.FileExists(@"backups\movida.db"));

        _operations.ReplaceFile(@"backups\movida.db", @"backups\origen.db");
        Assert.True(_operations.FileExists(@"backups\origen.db"));
        Assert.False(_operations.FileExists(@"backups\movida.db"));

        Assert.Equal(["origen.db"], _operations.EnumerateFiles("backups"));
    }

    [Fact]
    public void Type_DoesNotExposeDeleteOperationsOrAclApis()
    {
        var methods = typeof(IDatabaseFileOperations).GetMethods(BindingFlags.Public | BindingFlags.Instance);
        Assert.DoesNotContain(methods, method => method.Name.Contains("Delete", StringComparison.OrdinalIgnoreCase));

        var source = typeof(DatabaseFileOperations).Assembly
            .GetType("UPlay.Infrastructure.BaseDatos.DatabaseFileOperations", throwOnError: true)!;
        Assert.NotNull(source);
        Assert.DoesNotContain(
            source.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static),
            method => method.Name.Contains("AccessControl", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Constants_FormatNamesPerPlan()
    {
        var utc = new DateTimeOffset(2026, 12, 31, 10, 15, 0, 123, TimeSpan.Zero);
        var backup = DatabaseConstants.BuildBackupFileName(1, 2, utc, "abcd1234");
        var damaged = DatabaseConstants.BuildDamagedFileName(utc, "abcd1234");

        Assert.Equal("pre-migration-v1-to-v2-20261231T101500123Z-abcd1234.db", backup);
        Assert.Matches(DatabaseConstants.BackupNameRegex, backup);
        Assert.Equal("damaged-20261231T101500123Z-abcd1234.db", damaged);
        Assert.Matches(DatabaseConstants.DamagedNameRegex, damaged);
        Assert.DoesNotMatch(DatabaseConstants.BackupNameRegex, damaged);

        var nonce = DatabaseConstants.CreateNonce();
        Assert.Matches("^[0-9a-f]{8}$", nonce);
        Assert.Equal(0x47485542, DatabaseConstants.ApplicationId);
        Assert.Equal(1, DatabaseConstants.CurrentSchemaVersion);
    }
}
