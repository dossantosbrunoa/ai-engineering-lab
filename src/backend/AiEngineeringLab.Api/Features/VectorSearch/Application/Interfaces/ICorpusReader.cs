using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces.Results;

namespace AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces;

/// <summary>The local corpus of sample passages.</summary>
public interface ICorpusReader
{
    /// <summary>The corpus, already checked, or why it cannot be used.</summary>
    Task<CorpusLoadResult> LoadAsync(CancellationToken cancellationToken);
}
