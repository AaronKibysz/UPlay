using System.IO;
using Microsoft.Data.Sqlite;
using UPlay.Infrastructure.BaseDatos;
using Xunit;

namespace UPlay.Infrastructure.Tests.BaseDatos.TestSupport;

public sealed class SqliteConnectionFactoryTests
{
    private static readonly string DbPath = Path.Combine(
        Path.GetTempPath(),
        "GAMEHUB-Tests",
        "gamehub.db");

    [Theory]
    [InlineData(SqliteOpenMode.ReadOnly)]
    [InlineData(SqliteOpenMode.ReadWrite)]
    [InlineData(SqliteOpenMode.ReadWriteCreate)]
    public void BuildConnectionString_HasFixedPlanParameters(SqliteOpenMode mode)
    {
        var connectionString = SqliteConnectionFactory.BuildConnectionString(DbPath, mode);
        var parsed = new SqliteConnectionStringBuilder(connectionString);

        Assert.Equal(DbPath, parsed.DataSource);
        Assert.Equal(mode, parsed.Mode);
        Assert.False(parsed.Pooling);
        Assert.True(parsed.ForeignKeys);
        Assert.Equal(DatabaseConstants.DefaultTimeoutSeconds, parsed.DefaultTimeout);
        Assert.DoesNotContain("Cache", connectionString, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void FactoryMethods_SelectExpectedMode()
    {
        var factory = new SqliteConnectionFactory();

        using var readOnly = factory.CreateReadOnly(DbPath);
        using var readWrite = factory.CreateReadWrite(DbPath);
        using var create = factory.CreateReadWriteCreate(DbPath);

        Assert.Equal(SqliteOpenMode.ReadOnly, Parse(readOnly).Mode);
        Assert.Equal(SqliteOpenMode.ReadWrite, Parse(readWrite).Mode);
        Assert.Equal(SqliteOpenMode.ReadWriteCreate, Parse(create).Mode);
    }

    [Fact]
    public void CreateCommand_SetsTimeoutAndTransaction()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = SqliteConnectionFactory.CreateCommand(connection, "SELECT 1;", transaction);

        Assert.Equal(DatabaseConstants.DefaultTimeoutSeconds, command.CommandTimeout);
        Assert.Same(transaction, command.Transaction);
        Assert.Equal("SELECT 1;", command.CommandText);
    }

    [Fact]
    public void Timeout_IsFiveSeconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(5), SqliteConnectionFactory.OperationTimeout);
        Assert.Equal(5, DatabaseConstants.DefaultTimeoutSeconds);
    }

    [Fact]
    public void CreateOperationCancellation_RespectsExternalCancellation()
    {
        using var external = new CancellationTokenSource();
        external.Cancel();
        using var linked = SqliteConnectionFactory.CreateOperationCancellation(external.Token);

        Assert.True(linked.IsCancellationRequested);
    }

    private static SqliteConnectionStringBuilder Parse(SqliteConnection connection) =>
        new(connection.ConnectionString);
}
