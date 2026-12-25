using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Api.Features.VectorSearch.Application.Results;

/// <summary>The errors of the corpus and of the embedding model, with their parameters. The loading and the search report them the same way.</summary>
public static class VectorSearchErrors
{
    /// <summary>For a result without a corpus.</summary>
    public static LabError Corpus(CorpusLoadResult result) => result.Reason is { } reason
        ? new LabError(result.ErrorCode!, Parameters: new Dictionary<string, object> { ["reason"] = reason })
        : new LabError(result.ErrorCode!);

    public static LabError Ollama(string code, string model) => code == VectorSearchErrorCodes.ModelNotAvailable
        ? new LabError(code, Parameters: new Dictionary<string, object> { ["model"] = model })
        : new LabError(code);

    public static LabError ModelChanged(string storedDigest, string currentDigest) =>
        new(VectorSearchErrorCodes.EmbeddingModelChanged, Parameters: new Dictionary<string, object>
        {
            ["storedDigest"] = storedDigest[..Math.Min(12, storedDigest.Length)],
            ["currentDigest"] = currentDigest[..Math.Min(12, currentDigest.Length)],
        });
}
