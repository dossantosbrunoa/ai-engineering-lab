using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Domain.TokenEmbeddings;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Application.UseCases.TokenEmbeddings;

/// <summary>
/// The three operations of LAB-007. Every request is tokenized again here: the browser sends only texts and positions,
/// never IDs, vectors or paths. The caller has checked the texts
/// (<see cref="TokenEmbeddingsValidator.ValidateTexts"/>). Model-file problems surface as exceptions of <see cref="IModelHolder"/>.
/// </summary>
public sealed class TokenEmbeddingsUseCase(IModelHolder holder, IOptions<TokenEmbeddingsSettings> settings)
{
    private ModelSpec Spec => holder.Spec;

    public Outcome<TokenizeResult> Tokenize(TokenizeInput input)
    {
        var (a, b, countErrors) = EncodeBoth(input.TextA!, input.TextB!);
        return countErrors.Count > 0
            ? Outcome<TokenizeResult>.Failure(countErrors)
            : Outcome<TokenizeResult>.Success(new TokenizeResult(Spec.Identity, a, b));
    }

    /// <summary>Compares the table rows of two selected tokens. Any IDs and positions, including 0; no layers are loaded.</summary>
    public Outcome<CompareRowsResult> CompareRows(SelectionInput input)
    {
        var selection = Select(input, forLayers: false);
        if (selection.Errors.Count > 0) return Outcome<CompareRowsResult>.Failure(selection.Errors);
        var (tokenA, tokenB) = (selection.TokenA!, selection.TokenB!);

        var rowA = holder.ReadEmbeddingRow(tokenA.Id);
        var rowB = holder.ReadEmbeddingRow(tokenB.Id);
        return Outcome<CompareRowsResult>.Success(
            new CompareRowsResult(Spec.Identity, tokenA, tokenB, rowA, rowB, VectorComparison.Compare(rowA, rowB)));
    }

    /// <summary>
    /// Runs the layers on each whole sentence and compares the selected positions state by state. Must be called while
    /// holding the lab's gate. The whole sentence is calculated, also after the selected token, so that an unchanged
    /// vector after a changed suffix comes from the model's causal mask, not from cutting the input.
    /// </summary>
    public Outcome<RunLayersResult> RunLayers(SelectionInput input, CancellationToken cancellationToken)
    {
        var selection = Select(input, forLayers: true);
        if (selection.Errors.Count > 0) return Outcome<RunLayersResult>.Failure(selection.Errors);
        var (a, b) = (selection.A, selection.B);
        var (tokenA, tokenB) = (selection.TokenA!, selection.TokenB!);

        var model = holder.GetOrLoadModel(cancellationToken);
        var parallelism = Math.Max(1, settings.Value.MaxDegreeOfParallelism);
        var statesA = model.Run(a.Tokens.Select(token => token.Id).ToArray(), parallelism, cancellationToken);
        var statesB = model.Run(b.Tokens.Select(token => token.Id).ToArray(), parallelism, cancellationToken);

        var reference = a.ReferenceFor(tokenA.Position);
        var d = Spec.HiddenSize;
        var states = new StateComparison[statesA.Length];
        for (var s = 0; s < statesA.Length; s++)
        {
            var vectorA = statesA[s].AsSpan(tokenA.Position * d, d);
            var vectorB = statesB[s].AsSpan(tokenB.Position * d, d);
            var comparison = VectorComparison.Compare(vectorA, vectorB);
            var referenceCosine = reference is null
                ? null
                : VectorComparison.Compare(vectorA, statesA[s].AsSpan(reference.Position * d, d)).Cosine;
            states[s] = new StateComparison(s, comparison.Cosine, comparison.ExactlyIdentical, comparison.MaxAbsDifference, referenceCosine);
        }
        return Outcome<RunLayersResult>.Success(new RunLayersResult(Spec.Identity, tokenA, tokenB, reference, states));
    }

    private sealed record Selection(
        SentenceTokens A,
        SentenceTokens B,
        TokenItem? TokenA,
        TokenItem? TokenB,
        IReadOnlyList<LabError> Errors);

    private Selection Select(SelectionInput input, bool forLayers)
    {
        var (a, b, countErrors) = EncodeBoth(input.TextA!, input.TextB!);
        if (countErrors.Count > 0) return new Selection(a, b, null, null, countErrors);

        var errors = TokenEmbeddingsValidator.ValidateSelection(input, a, b, forLayers);
        return errors.Count > 0
            ? new Selection(a, b, null, null, errors)
            : new Selection(a, b, a.Tokens[input.PositionA!.Value], b.Tokens[input.PositionB!.Value], []);
    }

    private (SentenceTokens A, SentenceTokens B, IReadOnlyList<LabError> Errors) EncodeBoth(string textA, string textB)
    {
        var tokenizer = holder.GetTokenizer();
        var a = tokenizer.Encode(textA);
        var b = tokenizer.Encode(textB);
        return (a, b, TokenEmbeddingsValidator.ValidateCounts(a, b));
    }
}
