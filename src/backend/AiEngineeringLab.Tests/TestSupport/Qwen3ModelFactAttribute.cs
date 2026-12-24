namespace AiEngineeringLab.Tests.TestSupport;

/// <summary>
/// Skipped unless AI_LAB_QWEN3_MODEL_DIR points to the folder downloaded by models/qwen3-0.6b-base/prepare_model.mjs.
/// Local only, never in CI (ADR-010).
/// </summary>
public sealed class Qwen3ModelFactAttribute : FactAttribute
{
    public const string Variable = "AI_LAB_QWEN3_MODEL_DIR";

    public Qwen3ModelFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
        {
            Skip = $"Set {Variable} to the downloaded Qwen3-0.6B-Base folder to run this test.";
        }
    }
}
