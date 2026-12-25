namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>The local corpus of sample passages.</summary>
public interface ICorpusReader
{
    /// <summary>The corpus, already checked, or why it cannot be used.</summary>
    Task<CorpusLoadResult> LoadAsync(CancellationToken cancellationToken);
}
