namespace AiEngineeringLab.Domain.Text;

/// <summary>Checks of the UTF-16 code units of a text, the unit of string.Length in .NET and JavaScript.</summary>
public static class Utf16Text
{
    /// <summary>The name of the unit of the lengths and positions that the labs return.</summary>
    public const string CountingUnit = "utf16-code-unit";

    /// <summary>
    /// True when the text has half of a UTF-16 pair without its other half (a lone surrogate), which is not a character
    /// and cannot be encoded as UTF-8.
    /// </summary>
    public static bool HasLoneSurrogate(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                i++; // A valid pair.
                continue;
            }

            if (char.IsSurrogate(text[i])) return true;
        }

        return false;
    }
}
