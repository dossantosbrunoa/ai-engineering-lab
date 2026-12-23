namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

public static class HybridSearchLimits
{
    /// <summary>The limit validated in LAB-003 for the same model, as in LAB-004.</summary>
    public const int MaxTextLength = 600;

    public const long MaxRequestBodyBytes = 32 * 1024;

    public static readonly IReadOnlyList<int> AllowedK = [5, 10];

    /// <summary>Each method's first passages that take part in the fusion.</summary>
    public const int Candidates = 20;

    /// <summary>The fewest passages a usable corpus has, so the vector list always fills its candidates.</summary>
    public const int MinimumCorpusPassages = Candidates;

    /// <summary>The RRF constant; 60 is the value of Cormack, Clarke and Büttcher (2009) and of Azure AI Search.</summary>
    public const int RrfConstant = 60;

    /// <summary>BM25 settings: Apache Lucene's defaults, fixed in this lab.</summary>
    public const double K1 = 1.2;

    public const double B = 0.75;

    /// <summary>Characters of a stored passage sent with each result; the title links to the whole article.</summary>
    public const int TextStartLength = 300;

    public static readonly FixedSettings Settings = new(K1, B, Candidates, RrfConstant);
}
