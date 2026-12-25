namespace AiEngineeringLab.Infrastructure.Ollama;

/// <summary>Ollama's list of installed models (GET /api/tags).</summary>
public sealed record OllamaTags(IReadOnlyList<OllamaTag>? Models)
{
    /// <summary>The installed model with exactly this tag, or null.</summary>
    public OllamaTag? Find(string model) => Models?.FirstOrDefault(item => item.Name == model || item.Model == model);
}

/// <summary>One installed model. The digest identifies its files.</summary>
public sealed record OllamaTag(string? Name, string? Model, string? Digest);
