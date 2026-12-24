using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;

namespace AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

/// <summary>Returns the example searches, or the reason there are none, that a test chooses. No file is read.</summary>
public sealed class FakeExampleSearchesReader(ExampleLoadResult result) : IExampleSearchesReader
{
    public ExampleLoadResult Result { get; set; } = result;

    public Task<ExampleLoadResult> LoadAsync(CancellationToken cancellationToken) => Task.FromResult(Result);
}
