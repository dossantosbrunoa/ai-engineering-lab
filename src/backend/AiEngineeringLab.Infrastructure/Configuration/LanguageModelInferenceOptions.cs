namespace AiEngineeringLab.Infrastructure.Configuration;

/// <summary>
/// What the Ollama client of LAB-008 needs from the "LanguageModelInference" configuration section. The default address is for
/// an Ollama installed on this computer; Docker Compose overrides it with LanguageModelInference__OllamaBaseUrl.
/// </summary>
public sealed class LanguageModelInferenceOptions
{
    /// <summary>Ollama's address. Set by whoever runs the app, never by the browser.</summary>
    public Uri OllamaBaseUrl { get; set; } = new("http://127.0.0.1:11434");

    /// <summary>The exact model tag; there is no fallback to another tag.</summary>
    public string Model { get; set; } = "qwen3:4b";
}
