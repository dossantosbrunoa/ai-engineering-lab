namespace AiEngineeringLab.Infrastructure.Configuration;

/// <summary>
/// Where the model files of LAB-007 are, from the "TokenEmbeddings" configuration section (ADR-010). Docker Compose sets
/// the folder with TokenEmbeddings__ModelDirectory. It is never shown to the learner or sent by the browser.
/// </summary>
public sealed class TokenEmbeddingsOptions
{
    /// <summary>
    /// The folder with the files downloaded by models/qwen3-0.6b-base/prepare_model.mjs. A relative path is resolved
    /// against the API's content root.
    /// </summary>
    public string ModelDirectory { get; set; } = "../../../models/qwen3-0.6b-base";
}
