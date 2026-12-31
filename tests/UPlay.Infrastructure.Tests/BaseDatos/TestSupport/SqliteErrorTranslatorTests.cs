using System.IO;
using Microsoft.Data.Sqlite;
using UPlay.Application.BaseDatos;
using UPlay.Infrastructure.BaseDatos;
using Xunit;

namespace UPlay.Infrastructure.Tests.BaseDatos.TestSupport;

public sealed class SqliteErrorTranslatorTests
{
    [Theory]
    [InlineData(5, DatabaseProblem.Locked)]
    [InlineData(6, DatabaseProblem.Locked)]
    [InlineData(11, DatabaseProblem.Corrupt)]
    [InlineData(26, DatabaseProblem.UnknownFormat)]
    [InlineData(10, DatabaseProblem.DiskFullOrIoError)]
    [InlineData(13, DatabaseProblem.DiskFullOrIoError)]
    [InlineData(3, DatabaseProblem.AccessDenied)]
    [InlineData(8, DatabaseProblem.AccessDenied)]
    [InlineData(14, DatabaseProblem.AccessDenied)]
    [InlineData(999, DatabaseProblem.Unknown)]
    public void Translate_SqliteCode_MapsToDomainProblem(int code, DatabaseProblem expected)
    {
        var exception = new SqliteException("fallo ficticio", code);

        Assert.Equal(expected, SqliteErrorTranslator.Translate(exception));
        Assert.Equal(code & 0xFF, SqliteErrorTranslator.GetPrimarySqliteCode(exception));
    }

    [Theory]
    [InlineData(5 | (2 << 8), DatabaseProblem.Locked)]
    [InlineData(11 | (1 << 8), DatabaseProblem.Corrupt)]
    [InlineData(26 | (1 << 8), DatabaseProblem.UnknownFormat)]
    public void Translate_ExtendedResultCode_UsesPrimaryCode(int extendedCode, DatabaseProblem expected)
    {
        var exception = new SqliteException("fallo extendido ficticio", extendedCode);

        Assert.Equal(expected, SqliteErrorTranslator.Translate(exception));
    }

    [Fact]
    public void Translate_IOException_ReturnsDiskOrIoProblem()
    {
        Assert.Equal(
            DatabaseProblem.DiskFullOrIoError,
            SqliteErrorTranslator.Translate(new IOException("disco ficticio")));
    }

    [Fact]
    public void Translate_UnauthorizedAccessException_ReturnsAccessDenied()
    {
        Assert.Equal(
            DatabaseProblem.AccessDenied,
            SqliteErrorTranslator.Translate(new UnauthorizedAccessException("permiso ficticio")));
    }

    [Fact]
    public void Translate_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => SqliteErrorTranslator.Translate((Exception)null!));
        Assert.Throws<ArgumentNullException>(() => SqliteErrorTranslator.Translate((SqliteException)null!));
    }
}
