using System.Net.Sockets;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using Npgsql;

namespace AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database;

/// <summary>Turns a database exception into one of the lab's stable error codes. Exception messages are never shown.</summary>
public static class DatabaseErrors
{
    // PostgreSQL error codes (SQLSTATE): a table or the vector type does not exist yet, or a statement was cancelled
    // by statement_timeout.
    private const string UndefinedTable = "42P01";
    private const string UndefinedObject = "42704";
    private const string QueryCanceled = "57014";

    /// <summary>The stable code for this exception, or null when it is not a database problem.</summary>
    public static string? Classify(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            switch (current)
            {
                case DatabaseUnavailableException:
                    return HybridSearchErrorCodes.DatabaseUnavailable;
                case PostgresException { SqlState: UndefinedTable or UndefinedObject }:
                    return HybridSearchErrorCodes.DatabaseNotPrepared;
                case PostgresException { SqlState: QueryCanceled }:
                case TimeoutException:
                case NpgsqlException { InnerException: TimeoutException }:
                    return HybridSearchErrorCodes.DatabaseTimeout;
                case PostgresException:
                    return HybridSearchErrorCodes.Failed;
                case SocketException:
                case NpgsqlException:
                    return HybridSearchErrorCodes.DatabaseUnavailable;
            }
        }

        return null;
    }
}
