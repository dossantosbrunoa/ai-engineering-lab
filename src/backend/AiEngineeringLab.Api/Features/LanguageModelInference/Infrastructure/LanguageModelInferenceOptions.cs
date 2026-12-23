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
}
