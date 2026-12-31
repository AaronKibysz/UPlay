using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UPlay.Application.BaseDatos;
using UPlay.Infrastructure.BaseDatos;
using Xunit;

namespace UPlay.Infrastructure.Tests.BaseDatos.TestSupport;

public sealed class BaselineTests : IDisposable
{
    private readonly string _testRoot;
    private readonly string _dbPath;

    public BaselineTests()
    {
        _testRoot = Path.Combine(Path.GetTempPath(), $"GAMEHUB-Tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_testRoot);
        _dbPath = Path.Combine(_testRoot, DatabaseConstants.DatabaseFileName);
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
    public void ProductionModel_HasNoBusinessEntitiesAndPassesConventions()
    {
        using var context = CreateContext();

        Assert.Empty(context.Model.GetEntityTypes());
        Assert.Empty(DatabaseConventions.Validate(context.Model));
    }

    [Fact]
    public void Catalog_Production_ContainsOnlyInitialBaseline()
    {
        var catalog = DatabaseMigrationCatalog.CreateProduction();

        Assert.Equal(1, catalog.CurrentVersion);
        var entry = Assert.Single(catalog.Entries);
        Assert.Equal(1, entry.Version);
        Assert.Equal("20261230000000_InitialBaseline", entry.MigrationId);
        Assert.Equal("InitialBaseline", entry.Name);
        Assert.Equal(typeof(UPlay.Infrastructure.BaseDatos.Migrations.InitialBaseline), entry.MigrationType);
        Assert.True(catalog.HasMigrationPath(0, 1));
        Assert.True(catalog.HasMigrationPath(1, 1));
        Assert.False(catalog.HasMigrationPath(1, 2));
        Assert.False(catalog.HasMigrationPath(0, 2));
        Assert.False(catalog.TryGet(0, out _));
        Assert.Equal("20261230000000_InitialBaseline", catalog.GetMigrationId(1));
        Assert.Null(catalog.GetMigrationId(9));
    }

    [Fact]
    public void Catalog_RejectsDuplicateOrEmptyEntries()
    {
        Assert.Throws<ArgumentException>(() => new DatabaseMigrationCatalog([]));
        Assert.Throws<ArgumentException>(() => new DatabaseMigrationCatalog(
        [
            new DatabaseMigrationEntry(1, "a", "A", typeof(UPlay.Infrastructure.BaseDatos.Migrations.InitialBaseline)),
            new DatabaseMigrationEntry(1, "b", "B", typeof(UPlay.Infrastructure.BaseDatos.Migrations.InitialBaseline))
        ]));
    }

    [Fact]
    public void GenerateScript_InitialBaseline_CreatesHistoryAndPragmasInTransaction()
    {
        var factory = new SqliteConnectionFactory();
        var connectionString = SqliteConnectionFactory.BuildConnectionString(
            _dbPath,
            SqliteOpenMode.ReadWriteCreate);
        var options = new DbContextOptionsBuilder<GameHubDbContext>()
            .UseSqlite(connectionString)
            .Options;

        string script;
        using (var context = new GameHubDbContext(options))
        {
            var migrator = context.GetService<IMigrator>();
            script = migrator.GenerateScript(
                fromMigration: null,
                toMigration: "20261230000000_InitialBaseline",
                options: MigrationsSqlGenerationOptions.NoTransactions);
        }

        Assert.DoesNotContain("BEGIN", script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("COMMIT", script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ROLLBACK", script, StringComparison.OrdinalIgnoreCase);

        using (var connection = factory.CreateReadWriteCreate(_dbPath))
        {
            connection.Open();
            using (var transaction = connection.BeginTransaction())
            {
                using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;
                    command.CommandText = script;
                    command.ExecuteNonQuery();
                }

                transaction.Commit();
            }

            Assert.Equal(
                (long)DatabaseConstants.ApplicationId,
                Scalar(connection, "PRAGMA application_id;"));
            Assert.Equal(1L, Scalar(connection, "PRAGMA user_version;"));
            Assert.Equal("ok", Scalar(connection, "PRAGMA integrity_check;") as string);
            Assert.Equal(
                1L,
                Scalar(connection, "SELECT COUNT(*) FROM \"__EFMigrationsHistory\";"));
            Assert.Equal(
                "20261230000000_InitialBaseline",
                Scalar(connection, "SELECT \"MigrationId\" FROM \"__EFMigrationsHistory\";") as string);

            var userTables = new List<string>();
            using (var command = SqliteConnectionFactory.CreateCommand(
                connection,
                "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name;"))
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    userTables.Add(reader.GetString(0));
                }
            }

            Assert.Equal(["__EFMigrationsHistory"], userTables);
        }
    }

    private GameHubDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<GameHubDbContext>()
            .UseSqlite(SqliteConnectionFactory.BuildConnectionString(_dbPath, SqliteOpenMode.ReadWriteCreate))
            .Options;
        return new GameHubDbContext(options);
    }

    private static object? Scalar(SqliteConnection connection, string sql)
    {
        using var command = SqliteConnectionFactory.CreateCommand(connection, sql);
        return command.ExecuteScalar();
    }
}
