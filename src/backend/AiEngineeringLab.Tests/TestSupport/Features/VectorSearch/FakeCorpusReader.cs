using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;

namespace AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;

/// <summary>Returns the corpus, or the problem with it, that a test chooses. No file is read.</summary>
public sealed class FakeCorpusReader(Corpus corpus) : ICorpusReader
{
    public CorpusLoadResult Result { get; set; } = new(corpus, null, null);

    public Task<CorpusLoadResult> LoadAsync(CancellationToken cancellationToken) => Task.FromResult(Result);
}
