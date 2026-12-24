namespace AiEngineeringLab.Tests.TestSupport;

/// <summary>
/// Skipped unless AI_LAB_OLLAMA_URL is set (for example http://127.0.0.1:11434), because it needs a running
/// Ollama with the model already downloaded. It checks the integration, never the meaning of the scores.
/// </summary>
public sealed class OllamaFactAttribute : FactAttribute
{
    public const string Variable = "AI_LAB_OLLAMA_URL";

    public OllamaFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
        {
            Skip = $"Set {Variable} to run this test against a real Ollama.";
        }
    }
}
