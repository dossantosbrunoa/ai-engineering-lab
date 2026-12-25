using System.Net.Sockets;
using AiEngineeringLab.Application.Database;
using Npgsql;

namespace AiEngineeringLab.Infrastructure.PostgreSql;

/// <summary>Finds out what an exception of Npgsql or PostgreSQL means. Exception messages are never shown.</summary>
public sealed class DatabaseFailureClassifier : IDatabaseFailureClassifier
{
    // PostgreSQL error codes (SQLSTATE): a table or the vector type does not exist yet, or a statement was cancelled
    // by statement_timeout.
    private const string UndefinedTable = "42P01";
    private const string UndefinedObject = "42704";
    private const string QueryCanceled = "57014";

    /// <summary>The reason of this exception or of one that it wraps, or null when it is not a database problem.</summary>
    public DatabaseFailure? Classify(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            switch (current)
            {
                case DatabaseUnavailableException:
                    return DatabaseFailure.Unavailable;
                case PostgresException { SqlState: UndefinedTable or UndefinedObject }:
                    return DatabaseFailure.NotPrepared;
                case PostgresException { SqlState: QueryCanceled }:
                case TimeoutException:
                case NpgsqlException { InnerException: TimeoutException }:
                    return DatabaseFailure.Timeout;
                case PostgresException:
                    return DatabaseFailure.Other;
                case SocketException:
                case NpgsqlException:
                    return DatabaseFailure.Unavailable;
            }
        }

        return null;
    }
}
