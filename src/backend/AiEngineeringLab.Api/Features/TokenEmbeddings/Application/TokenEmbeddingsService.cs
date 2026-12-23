using AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Endpoints;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Infrastructure;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Infrastructure.Files;
using AiEngineeringLab.Api.Http;
using Microsoft.Extensions.Options;
using static AiEngineeringLab.Api.Features.TokenEmbeddings.Domain.TokenEmbeddingsErrorCodes;

namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Application;

/// <summary>The result of an operation: a value, or the stable errors that explain why there is none.</summary>
public sealed record Outcome<T>(T? Value, IReadOnlyList<LabError> Errors) where T : class
{
    public static Outcome<T> Ok(T value) => new(value, []);

    public static Outcome<T> Fail(params LabError[] errors) => new(null, errors);
}

/// <summary>
/// The three operations of LAB-007. Every request is tokenized again here: the browser sends only texts and positions,
/// never IDs, vectors or paths. Model-file problems surface as <see cref="ModelFilesException"/>.
/// </summary>
public sealed class TokenEmbeddingsService(ModelHolder holder, IOptions<TokenEmbeddingsOptions> options)
{
    private ModelSpec Spec => holder.Spec;

    public Outcome<TokenizeResponse> Tokenize(TokenizeRequest request)
    {
        var textErrors = ValidateTexts(request.TextA, request.TextB);
        if (textErrors.Count > 0) return Outcome<TokenizeResponse>.Fail([.. textErrors]);

        var (a, b, countErrors) = EncodeBoth(request.TextA!, request.TextB!);
        return countErrors.Count > 0
            ? Outcome<TokenizeResponse>.Fail([.. countErrors])
            : Outcome<TokenizeResponse>.Ok(new TokenizeResponse(Spec.Identity, a, b, TokenEmbeddingsLimits.MaxTokens));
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
            rowA[..TokenEmbeddingsLimits.PreviewLength],
            rowB[..TokenEmbeddingsLimits.PreviewLength],
            rowA[^TokenEmbeddingsLimits.TailLength..],
            rowB[^TokenEmbeddingsLimits.TailLength..],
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
        var (a, b) = (selection.A!, selection.B!);
        var (tokenA, tokenB) = (selection.TokenA!, selection.TokenB!);

        var model = holder.GetOrLoadModel(cancellationToken);
        var parallelism = Math.Max(1, options.Value.MaxDegreeOfParallelism);
        var statesA = model.Run(a.Tokens.Select(token => token.Id).ToArray(), parallelism, cancellationToken);
        var statesB = model.Run(b.Tokens.Select(token => token.Id).ToArray(), parallelism, cancellationToken);

        var reference = ReferencePosition(a.Tokens, tokenA.Position) is { } r ? a.Tokens[r] : null;
        var d = Spec.HiddenSize;
        var states = new StateComparison[statesA.Length];
        for (var s = 0; s < statesA.Length; s++)
        {
            var vectorA = statesA[s].AsSpan(tokenA.Position * d, d);
            var vectorB = statesB[s].AsSpan(tokenB.Position * d, d);
            var comparison = VectorComparison.Compare(vectorA, vectorB);
            var referenceCosine = reference is null
                ? null
                : VectorComparison.Cosine(vectorA, statesA[s].AsSpan(reference.Position * d, d));
            states[s] = new StateComparison(s, comparison.Cosine, comparison.ExactlyIdentical, comparison.MaxAbsDifference, referenceCosine);
        }
        return Outcome<RunLayersResponse>.Ok(new RunLayersResponse(Spec.Identity, tokenA, tokenB, reference, states));
    }

    /// <summary>
    /// The reference token (LAB-007 specification, "Reference rule"): the nearest position before the selected one in
    /// sentence A with a different ID, never position 0; otherwise the nearest such position after it; otherwise none.
    /// </summary>
    public static int? ReferencePosition(IReadOnlyList<TokenItem> tokens, int selected)
    {
        var id = tokens[selected].Id;
        for (var p = selected - 1; p >= 1; p--)
        {
            if (tokens[p].Id != id) return p;
        }
        for (var p = selected + 1; p < tokens.Count; p++)
        {
            if (tokens[p].Id != id) return p;
        }
        return null;
    }

    private sealed record Selection(
        SentenceTokens? A,
        SentenceTokens? B,
        TokenItem? TokenA,
        TokenItem? TokenB,
        IReadOnlyList<LabError> Errors);

    private Selection Select(SelectionRequest request, bool forLayers)
    {
        var textErrors = ValidateTexts(request.TextA, request.TextB);
        if (textErrors.Count > 0) return new Selection(null, null, null, null, textErrors);

        var (a, b, countErrors) = EncodeBoth(request.TextA!, request.TextB!);
        if (countErrors.Count > 0) return new Selection(a, b, null, null, countErrors);

        var errors = new List<LabError>();
        CheckPosition(request.PositionA, a, "positionA", forLayers, errors);
        CheckPosition(request.PositionB, b, "positionB", forLayers, errors);
        if (errors.Count > 0) return new Selection(a, b, null, null, errors);

        var tokenA = a.Tokens[request.PositionA!.Value];
        var tokenB = b.Tokens[request.PositionB!.Value];
        if (forLayers && tokenA.Id != tokenB.Id)
        {
            errors.Add(new LabError(TokenIdsDiffer, null, new Dictionary<string, object> { ["idA"] = tokenA.Id, ["idB"] = tokenB.Id }));
            return new Selection(a, b, null, null, errors);
        }
        return new Selection(a, b, tokenA, tokenB, []);
    }

    private static void CheckPosition(int? position, SentenceTokens sentence, string field, bool forLayers, List<LabError> errors)
    {
        if (position is not { } p || p < 0 || p >= sentence.Tokens.Count)
        {
            errors.Add(new LabError(PositionOutOfRange, field, new Dictionary<string, object> { ["max"] = sentence.Tokens.Count - 1 }));
        }
        else if (forLayers && p == 0)
        {
            // Position 0 has nothing before it, so its vectors can never change with context.
            errors.Add(new LabError(PositionZeroNotAllowed, field));
        }
    }

    private (SentenceTokens A, SentenceTokens B, IReadOnlyList<LabError> Errors) EncodeBoth(string textA, string textB)
    {
        var tokenizer = holder.GetFiles().Tokenizer;
        var a = tokenizer.Encode(textA);
        var b = tokenizer.Encode(textB);
        var errors = new List<LabError>();
        CheckCount(a, "textA", errors);
        CheckCount(b, "textB", errors);
        return (a, b, errors);
    }

    private static void CheckCount(SentenceTokens sentence, string field, List<LabError> errors)
    {
        if (sentence.Tokens.Count > TokenEmbeddingsLimits.MaxTokens)
        {
            errors.Add(new LabError(TooManyTokens, field, new Dictionary<string, object>
            {
                ["max"] = TokenEmbeddingsLimits.MaxTokens,
                ["actual"] = sentence.Tokens.Count,
            }));
        }
    }

    /// <summary>Checks done before tokenization, so they never need the model files.</summary>
    public static IReadOnlyList<LabError> ValidateTexts(string? textA, string? textB)
    {
        var errors = new List<LabError>();
        CheckText(textA, "textA", errors);
        CheckText(textB, "textB", errors);
        return errors;
    }

    private static void CheckText(string? text, string field, List<LabError> errors)
    {
        if (string.IsNullOrEmpty(text))
        {
            errors.Add(new LabError(TextRequired, field));
        }
        else if (text.Length > TokenEmbeddingsLimits.MaxTextLength)
        {
            errors.Add(new LabError(TextTooLong, field, new Dictionary<string, object>
            {
                ["max"] = TokenEmbeddingsLimits.MaxTextLength,
                ["actual"] = text.Length,
            }));
        }
    }
}
