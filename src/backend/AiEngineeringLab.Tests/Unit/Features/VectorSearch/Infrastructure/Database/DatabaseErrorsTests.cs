using System.Net.Sockets;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database;
using Npgsql;

namespace AiEngineeringLab.Tests.Unit.Features.VectorSearch.Infrastructure.Database;

public sealed class DatabaseErrorsTests
{
    [Fact]
    public void ConnectionProblems_AreUnavailable()
    {
        Assert.Equal("DATABASE_UNAVAILABLE", DatabaseErrors.Classify(new NpgsqlException("x", new SocketException())));
        Assert.Equal("DATABASE_UNAVAILABLE", DatabaseErrors.Classify(new SocketException()));
        Assert.Equal("DATABASE_UNAVAILABLE", DatabaseErrors.Classify(new DatabaseUnavailableException(new TimeoutException())));
    }

    [Fact]
    public void Timeouts_HaveTheirOwnCode()
    {
        Assert.Equal("DATABASE_TIMEOUT", DatabaseErrors.Classify(new NpgsqlException("x", new TimeoutException())));
        Assert.Equal("DATABASE_TIMEOUT", DatabaseErrors.Classify(new TimeoutException()));
    }

    [Theory]
    [InlineData("42P01", "DATABASE_NOT_PREPARED")] // The table does not exist.
    [InlineData("42704", "DATABASE_NOT_PREPARED")] // The vector type does not exist.
    [InlineData("57014", "DATABASE_TIMEOUT")] // Cancelled by statement_timeout.
    [InlineData("23505", "VECTOR_DATABASE_FAILED")] // Any other PostgreSQL error.
    public void PostgreSqlErrors_AreClassifiedByTheirSqlState(string sqlState, string expected)
    {
        var exception = new PostgresException("x", "ERROR", "ERROR", sqlState);

        Assert.Equal(expected, DatabaseErrors.Classify(exception));
        Assert.Equal(expected, DatabaseErrors.Classify(new InvalidOperationException("wrapper", exception)));
    }

    [Fact]
    public void OtherExceptions_AreNotDatabaseErrors() =>
        Assert.Null(DatabaseErrors.Classify(new InvalidOperationException("not a database error")));
}
