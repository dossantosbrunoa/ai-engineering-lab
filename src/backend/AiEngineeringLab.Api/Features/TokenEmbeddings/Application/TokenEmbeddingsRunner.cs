using AiEngineeringLab.Api.Features.TokenEmbeddings.Application.Results;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Endpoints;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Infrastructure;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Infrastructure.Files;
using AiEngineeringLab.Api.Http;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Application;

/// <summary>
/// The three operations of LAB-007. Every request is tokenized again here: the browser sends only texts and positions,
/// never IDs, vectors or paths. The caller has checked the texts
/// (<see cref="TokenEmbeddingsValidator.ValidateTexts"/>). Model-file problems surface as <see cref="ModelFilesException"/>.
/// </summary>
public sealed class TokenEmbeddingsRunner(ModelHolder holder, IOptions<TokenEmbeddingsOptions> options)
{
    /// <summary>Numbers of each table row shown in the comparison of table rows.</summary>
    private const int PreviewLength = 8;

    /// <summary>Last numbers of each table row, shown after the preview so both ends of the row are visible.</summary>
    private const int TailLength = 3;

    private ModelSpec Spec => holder.Spec;

    public Outcome<TokenizeResponse> Tokenize(TokenizeRequest request)
    {
        var (a, b, countErrors) = EncodeBoth(request.TextA!, request.TextB!);
        return countErrors.Count > 0
            ? Outcome<TokenizeResponse>.Fail([.. countErrors])
            : Outcome<TokenizeResponse>.Ok(new TokenizeResponse(Spec.Identity, a, b, SentenceTokens.MaxTokens));
    }

    /// <summary>Compares the table rows of two selected tokens. Any IDs and positions, including 0; no layers are loaded.</summary>
    public Outcome<CompareRowsResponse> CompareRows(SelectionRequest request)
    {
        var selection = Select(request, forLayers: false);
        if (selection.Errors.Count > 0) return Outcome<CompareRowsResponse>.Fail([.. selection.Errors]);
        var (tokenA, tokenB) = (selection.TokenA!, selection.TokenB!);

        var reader = holder.GetFiles().Reader;
        var rowA = Qwen3ModelLoader.ReadEmbeddingRow(reader, Spec, tokenA.Id);
        var rowB = Qwen3ModelLoader.ReadEmbeddingRow(reader, Spec, tokenB.Id);
        var comparison = VectorComparison.Compare(rowA, rowB);
        return Outcome<CompareRowsResponse>.Ok(new CompareRowsResponse(
            Spec.Identity,
            tokenA,
            tokenB,
            rowA[..PreviewLength],
            rowB[..PreviewLength],
            rowA[^TailLength..],
            rowB[^TailLength..],
            comparison.Cosine,
            comparison.ZeroVector,
            comparison.ExactlyIdentical,
            comparison.MaxAbsDifference));
    }

    /// <summary>
    /// Runs the layers on each whole sentence and compares the selected positions state by state. Must be called while
    /// holding the lab's gate. The whole sentence is calculated, also after the selected token, so that an unchanged
    /// vector after a changed suffix comes from the model's causal mask, not from cutting the input.
    /// </summary>
    public Outcome<RunLayersResponse> RunLayers(SelectionRequest request, CancellationToken cancellationToken)
    {
        var selection = Select(request, forLayers: true);
        if (selection.Errors.Count > 0) return Outcome<RunLayersResponse>.Fail([.. selection.Errors]);
        var (a, b) = (selection.A, selection.B);
        var (tokenA, tokenB) = (selection.TokenA!, selection.TokenB!);

        var model = holder.GetOrLoadModel(cancellationToken);
        var parallelism = Math.Max(1, options.Value.MaxDegreeOfParallelism);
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
        return Outcome<RunLayersResponse>.Ok(new RunLayersResponse(Spec.Identity, tokenA, tokenB, reference, states));
    }

    private sealed record Selection(
        SentenceTokens A,
        SentenceTokens B,
        TokenItem? TokenA,
        TokenItem? TokenB,
        IReadOnlyList<LabError> Errors);

    private Selection Select(SelectionRequest request, bool forLayers)
    {
        var (a, b, countErrors) = EncodeBoth(request.TextA!, request.TextB!);
        if (countErrors.Count > 0) return new Selection(a, b, null, null, countErrors);

        var errors = TokenEmbeddingsValidator.ValidateSelection(request, a, b, forLayers);
        return errors.Count > 0
            ? new Selection(a, b, null, null, errors)
            : new Selection(a, b, a.Tokens[request.PositionA!.Value], b.Tokens[request.PositionB!.Value], []);
    }

    private (SentenceTokens A, SentenceTokens B, IReadOnlyList<LabError> Errors) EncodeBoth(string textA, string textB)
    {
        var tokenizer = holder.GetFiles().Tokenizer;
        var a = tokenizer.Encode(textA);
        var b = tokenizer.Encode(textB);
        return (a, b, TokenEmbeddingsValidator.ValidateCounts(a, b));
    }
}
