using System.IO;
using Microsoft.Data.Sqlite;
using Xunit;

namespace UPlay.Infrastructure.Tests.BaseDatos.TestSupport;

public sealed class PlataformaTests : IDisposable
{
    private readonly string _testRoot;
    private readonly string _dbPath;

    public PlataformaTests()
    {
        _testRoot = Path.Combine(Path.GetTempPath(), $"GAMEHUB-Tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_testRoot);
        _dbPath = Path.Combine(_testRoot, "gamehub.db");
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_testRoot))
        {
            Directory.Delete(_testRoot, recursive: true);
        }
    }

    [Fact]
    public void SqliteVersion_IsAtLeast_3_46_1()
    {
        using var connection = OpenConnection();
        var versionText = (string?)ExecuteScalar(connection, "SELECT sqlite_version();");

        Assert.NotNull(versionText);
        Assert.True(
            Version.TryParse(versionText, out var version),
            $"No se pudo interpretar la versión de SQLite: '{versionText}'.");
        Assert.True(
            version >= new Version(3, 46, 1),
            $"SQLite {versionText} no cumple el mínimo 3.46.1 del proveedor EF Core SQLite.");
    }

    [Fact]
    public void Pragmas_ApplicationIdAndUserVersion_CanBeReadAndWritten()
    {
        using var connection = OpenConnection();

        Assert.Equal(0L, ExecuteScalar(connection, "PRAGMA application_id;"));
        Assert.Equal(0L, ExecuteScalar(connection, "PRAGMA user_version;"));

        ExecuteNonQuery(connection, "PRAGMA application_id = 0x47485542;");
        ExecuteNonQuery(connection, "PRAGMA user_version = 3;");

        Assert.Equal(0x47485542L, ExecuteScalar(connection, "PRAGMA application_id;"));
        Assert.Equal(3L, ExecuteScalar(connection, "PRAGMA user_version;"));
    }

    [Fact]
    public void IntegrityCheck_OnNewDatabase_ReturnsOk()
    {
        using var connection = OpenConnection();

        Assert.Equal("ok", ExecuteScalar(connection, "PRAGMA integrity_check;") as string);
    }

    [Fact]
    public void UserVersion_IsRevertedWithRollback()
    {
        using var connection = OpenConnection();
        ExecuteNonQuery(connection, "PRAGMA user_version = 1;");

        using (var transaction = connection.BeginTransaction())
        {
            ExecuteNonQuery(connection, transaction, "PRAGMA user_version = 2;");
            transaction.Rollback();
        }

        Assert.Equal(1L, ExecuteScalar(connection, "PRAGMA user_version;"));
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection($"Data Source={_dbPath};Pooling=False");
        connection.Open();
        return connection;
    }

    private static object? ExecuteScalar(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }

    private static void ExecuteNonQuery(SqliteConnection connection, string sql)
    {
        ExecuteNonQuery(connection, null, sql);
    }

    private static void ExecuteNonQuery(SqliteConnection connection, SqliteTransaction? transaction, string sql)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
