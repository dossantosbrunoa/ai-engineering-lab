namespace AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

/// <summary>
/// The model that answered. <c>Validated</c> is true only when the installed digest equals the digest this lab was
/// evaluated with; a different digest is shown as a notice and does not block the run.
/// </summary>
public sealed record InferenceModel(string Tag, string? Digest, string EvaluatedDigest, bool Validated)
{
    /// <summary>
    /// Compares the installed digest with the evaluated one. The configuration can leave the evaluated digest empty or
    /// null: the model is then reported as not validated.
    /// </summary>
    public static InferenceModel For(string tag, string? digest, string? evaluatedDigest)
    {
        var evaluated = Normalize(evaluatedDigest);
        var validated = digest is not null && evaluated.Length > 0 && Normalize(digest) == evaluated;
        return new InferenceModel(tag, digest, evaluatedDigest ?? string.Empty, validated);
    }

    /// <summary>A digest without the optional "sha256:" prefix, in lower case, so both forms compare equal.</summary>
    private static string Normalize(string? digest)
    {
        var value = (digest ?? string.Empty).Trim();
        if (value.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) value = value["sha256:".Length..];
        return value.ToLowerInvariant();
    }
}
