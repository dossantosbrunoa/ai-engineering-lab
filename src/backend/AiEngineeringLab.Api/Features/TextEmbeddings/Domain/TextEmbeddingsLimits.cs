namespace AiEngineeringLab.Api.Features.TextEmbeddings.Domain;

public static class TextEmbeddingsLimits
{
    /// <summary>
    /// Chosen so that even text made only of rare characters fits the model's 2K input limit, so the
    /// lab never needs to explain how the model splits text (see the LAB-003 specification).
    /// </summary>
    public const int MaxTextLength = 600;

    public const long MaxRequestBodyBytes = 32 * 1024;
}
