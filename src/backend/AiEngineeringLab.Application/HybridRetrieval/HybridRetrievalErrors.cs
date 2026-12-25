using AiEngineeringLab.Application.Database;
using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Domain.HybridSearch;

namespace AiEngineeringLab.Application.HybridRetrieval;

/// <summary>
/// The errors of the corpus, the embedding model and the database, with their parameters. The loading and the requests
/// report them the same way.
/// </summary>
public static class HybridRetrievalErrors
{
    /// <summary>The code of a database failure; null, for any other exception, is the general failure.</summary>
    public static LabError Database(DatabaseFailure? failure) => new(failure switch
    {
        DatabaseFailure.Unavailable => HybridRetrievalErrorCodes.DatabaseUnavailable,
        DatabaseFailure.NotPrepared => HybridRetrievalErrorCodes.DatabaseNotPrepared,
        DatabaseFailure.Timeout => HybridRetrievalErrorCodes.DatabaseTimeout,
        _ => HybridRetrievalErrorCodes.Failed,
    });

    /// <summary>For a result without a corpus.</summary>
    public static LabError Corpus(CorpusLoadResult result) => result.Reason is { } reason
        ? new LabError(result.ErrorCode!, Parameters: new Dictionary<string, object> { ["reason"] = reason })
        : new LabError(result.ErrorCode!);

    public static LabError Ollama(string code, string model) => code == HybridRetrievalErrorCodes.ModelNotAvailable
        ? new LabError(code, Parameters: new Dictionary<string, object> { ["model"] = model })
        : new LabError(code);

    public static LabError ModelChanged(string storedDigest, string currentDigest) =>
        new(HybridRetrievalErrorCodes.EmbeddingModelChanged, Parameters: new Dictionary<string, object>
        {
            ["storedDigest"] = storedDigest[..Math.Min(12, storedDigest.Length)],
            ["currentDigest"] = currentDigest[..Math.Min(12, currentDigest.Length)],
        });
}
