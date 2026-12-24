namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;

public static class ReferenceToken
{
    /// <summary>
    /// The reference token (LAB-007 specification, "Reference rule"): the nearest position before the selected one in
    /// sentence A with a different ID, never position 0; otherwise the nearest such position after it; otherwise none.
    /// </summary>
    public static int? Position(IReadOnlyList<TokenItem> tokens, int selected)
    {
        var id = tokens[selected].Id;
        for (var p = selected - 1; p >= 1; p--)
        {
            if (tokens[p].Id != id) return p;
        }
        for (var p = selected + 1; p < tokens.Count; p++)
        {
            if (tokens[p].Id != id) return p;
        }
        return null;
    }
}
