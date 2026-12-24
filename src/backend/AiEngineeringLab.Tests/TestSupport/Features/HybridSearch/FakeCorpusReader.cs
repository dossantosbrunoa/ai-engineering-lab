using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;

namespace AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

/// <summary>Returns the corpus, or the problem with it, that a test chooses. No file is read.</summary>
public sealed class FakeCorpusReader(Corpus corpus) : ICorpusReader
{
    public CorpusLoadResult Result { get; set; } = new(corpus, null, null);

    public Task<CorpusLoadResult> LoadAsync(CancellationToken cancellationToken) => Task.FromResult(Result);
}
