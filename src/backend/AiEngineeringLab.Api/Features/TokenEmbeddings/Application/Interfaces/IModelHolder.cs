using AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;

namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Application.Interfaces;

/// <summary>
/// What the lab needs from the local model files: the tokenizer, single rows of the embedding table and the loaded
/// layers. Files that are missing or invalid surface as an exception, which the endpoints turn into a stable code.
/// </summary>
public interface IModelHolder
{
    /// <summary>The supported checkpoint: its identity and its shape.</summary>
    ModelSpec Spec { get; }

    /// <summary>The model's tokenizer. No layers are loaded.</summary>
    QwenTokenizer GetTokenizer();

    /// <summary>One row of the embedding table: the token's starting vector (state 0). No layers are loaded.</summary>
    float[] ReadEmbeddingRow(int id);

    /// <summary>The loaded layers. The first call loads them. Must be called while holding the lab's gate.</summary>
    Qwen3PartialModel GetOrLoadModel(CancellationToken cancellationToken);
}
