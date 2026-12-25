using System.Net.Sockets;
using AiEngineeringLab.Application.Database;
using AiEngineeringLab.Infrastructure.PostgreSql;
using Npgsql;

namespace AiEngineeringLab.Tests.Unit.Infrastructure.PostgreSql;

public sealed class DatabaseFailureClassifierTests
{
    private readonly DatabaseFailureClassifier classifier = new();

    [Fact]
    public void ConnectionProblems_AreUnavailable()
    {
        Assert.Equal(DatabaseFailure.Unavailable, classifier.Classify(new NpgsqlException("x", new SocketException())));
        Assert.Equal(DatabaseFailure.Unavailable, classifier.Classify(new SocketException()));
        Assert.Equal(DatabaseFailure.Unavailable, classifier.Classify(new DatabaseUnavailableException(new TimeoutException())));
    }

    [Fact]
    public void Timeouts_HaveTheirOwnReason()
    {
        Assert.Equal(DatabaseFailure.Timeout, classifier.Classify(new NpgsqlException("x", new TimeoutException())));
        Assert.Equal(DatabaseFailure.Timeout, classifier.Classify(new TimeoutException()));
    }

    [Theory]
    [InlineData("42P01", DatabaseFailure.NotPrepared)] // The table does not exist.
    [InlineData("42704", DatabaseFailure.NotPrepared)] // The vector type does not exist.
    [InlineData("57014", DatabaseFailure.Timeout)] // Cancelled by statement_timeout.
    [InlineData("23505", DatabaseFailure.Other)] // Any other PostgreSQL error.
    public void PostgreSqlErrors_AreClassifiedByTheirSqlState(string sqlState, DatabaseFailure expected)
    {
        var exception = new PostgresException("x", "ERROR", "ERROR", sqlState);

        Assert.Equal(expected, classifier.Classify(exception));
        Assert.Equal(expected, classifier.Classify(new InvalidOperationException("wrapper", exception)));
    }

    [Fact]
    public void OtherExceptions_AreNotDatabaseErrors() =>
        Assert.Null(classifier.Classify(new InvalidOperationException("not a database error")));
}
