namespace AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

/// <summary>The digest that identifies the exact model files, in the form used to compare two of them.</summary>
public static class ModelDigest
{
    /// <summary>
    /// A digest without the optional "sha256:" prefix, in lower case, so both forms compare equal. A missing digest
    /// becomes empty, so a model is then reported as not validated instead of failing the run.
    /// </summary>
    public static string Normalize(string? digest)
    {
        var value = (digest ?? string.Empty).Trim();
        if (value.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) value = value["sha256:".Length..];
        return value.ToLowerInvariant();
    }
}
