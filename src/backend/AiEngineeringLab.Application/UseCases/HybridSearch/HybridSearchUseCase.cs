using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Application.HybridRetrieval;

namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>
/// One search of the lab: the three lists of <see cref="HybridRetrievalService"/>, cut to the K passages the learner
/// asked for, and the measures of the methods when the text is a judged example.
/// </summary>
public sealed class HybridSearchUseCase(HybridRetrievalService retrieval, UsableExamplesService usableExamples, IExampleSearchesReader exampleSearches)
{
    public async Task<Outcome<SearchResult>> SearchAsync(SearchInput input, CancellationToken cancellationToken)
    {
        var text = input.Text!;
        var k = input.K!.Value;

        var retrieved = await retrieval.SearchAsync(text, cancellationToken);
        if (retrieved.Value is not { } found) return Outcome<SearchResult>.Failure(retrieved.Errors);

        // The example file is read and checked on every search; it is never a reason for the search to fail.
        var examples = await exampleSearches.LoadAsync(cancellationToken);
        var (usable, unavailable) = await usableExamples.GetAsync(examples, found.Collection, cancellationToken);
        Evaluation? evaluation = null;
        if (usable.FirstOrDefault(example => string.Equals(example.Text, text, StringComparison.Ordinal)) is { } judged)
        {
            evaluation = new Evaluation(judged, judged.Evaluate(
                k,
                [.. found.Lexical.Ranked.Select(item => item.Passage.SourceId)],
                [.. found.Vector.Select(item => item.Passage.SourceId)],
                [.. found.Hybrid.Select(item => item.Passage.SourceId)]));
        }

        return Outcome<SearchResult>.Success(new SearchResult(
            k, found.Passages, found.Lexical.SearchWords, found.Lexical.NotInCollection,
            [.. found.Lexical.Ranked.Take(k)], [.. found.Vector.Take(k)], [.. found.Hybrid.Take(k)],
            found.Timings, evaluation, unavailable));
    }
}
