namespace AiEngineeringLab.Api.Features.LanguageModelInference.Infrastructure;

/// <summary>
/// Settings of the "LanguageModelInference" configuration section (LAB-008, ADR-012). The defaults are for an Ollama
/// installed on this computer; Docker Compose overrides the address with LanguageModelInference__OllamaBaseUrl.
/// </summary>
public sealed class LanguageModelInferenceOptions
{
    public const string SectionName = "LanguageModelInference";

    /// <summary>Ollama's address. Set by whoever runs the app, never by the browser.</summary>
    public Uri OllamaBaseUrl { get; set; } = new("http://127.0.0.1:11434");

    /// <summary>The exact model tag; there is no fallback to another tag.</summary>
    public string Model { get; set; } = "qwen3:4b";

    /// <summary>
    /// The digest of the model files this lab was evaluated with (Qwen3-4B-Thinking-2507, Q4_K_M, on Ollama 0.40.19).
    /// A different installed digest is reported as an unvalidated model; it does not block the run.
    /// </summary>
    public string EvaluatedModelDigest { get; set; } = "359d7dd4bcdab3d86b87d73ac27966f4dbb9f5efdfcc75d34a8764a09474fae7";

    /// <summary>
    /// One budget for the whole run: reading the model list, loading the model and generating. Above nginx's default
    /// 60 s, so nginx has a longer limit for this route only (ADR-012).
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// The address to use as an HttpClient base address. A trailing slash keeps any path of the configured address
    /// when "api/generate" is added to it.
    /// </summary>
    public static Uri WithTrailingSlash(Uri address)
    {
        if (address.AbsolutePath.EndsWith('/')) return address;
        return new UriBuilder(address) { Path = address.AbsolutePath + "/" }.Uri;
    }

    /// <summary>
    /// A digest without the optional "sha256:" prefix, in lower case, so both forms compare equal. A missing digest
    /// becomes empty, so a model is then reported as not validated instead of failing the run.
    /// </summary>
    public static string NormalizeDigest(string? digest)
    {
        var value = (digest ?? string.Empty).Trim();
        if (value.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) value = value["sha256:".Length..];
        return value.ToLowerInvariant();
    }
}
