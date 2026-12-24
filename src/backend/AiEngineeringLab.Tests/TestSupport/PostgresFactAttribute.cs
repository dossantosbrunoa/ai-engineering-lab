namespace AiEngineeringLab.Tests.TestSupport;

/// <summary>
/// Skipped unless AI_LAB_POSTGRES_URL is set to a connection string for a PostgreSQL server with pgvector (for example
/// the lab's own: Host=127.0.0.1;Port=55432;Database=ai_lab;Username=ai_lab;Password=ai_lab_local). The tests create
/// and drop their own temporary database, so the learner's lab data is never touched. Never run in CI. Shared by the
/// opt-in PostgreSQL tests of every lab.
/// </summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public const string Variable = "AI_LAB_POSTGRES_URL";

    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
        {
            Skip = $"Set {Variable} to run this test against a real PostgreSQL with pgvector.";
        }
    }
}
