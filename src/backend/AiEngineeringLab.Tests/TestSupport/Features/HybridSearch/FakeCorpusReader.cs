using AiEngineeringLab.Application.UseCases.HybridSearch;
using AiEngineeringLab.Domain.HybridSearch;

namespace AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

/// <summary>Returns the corpus, or the problem with it, that a test chooses. No file is read.</summary>
public sealed class FakeCorpusReader(Corpus corpus) : ICorpusReader
{
    public CorpusLoadResult Result { get; set; } = new(corpus, null, null);

    public Task<CorpusLoadResult> LoadAsync(CancellationToken cancellationToken) => Task.FromResult(Result);
}
