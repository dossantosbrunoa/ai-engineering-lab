namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>The example searches with judged passages.</summary>
public interface IExampleSearchesReader
{
    /// <summary>The example searches, already checked, or the reason they cannot be used. Never an error of the search.</summary>
    Task<ExampleLoadResult> LoadAsync(CancellationToken cancellationToken);
}
