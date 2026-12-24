namespace AiEngineeringLab.Api.Features.VectorSearch.Domain;

public static class PassageText
{
    /// <summary>The first characters of a passage, shown with each result.</summary>
    public static string Start(string content) =>
        content.Length <= VectorSearchLimits.TextStartLength ? content : content[..VectorSearchLimits.TextStartLength];
}
