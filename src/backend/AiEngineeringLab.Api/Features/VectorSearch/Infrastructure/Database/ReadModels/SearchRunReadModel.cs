namespace AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.ReadModels;

/// <summary>The rows of one search, the plan PostgreSQL chose (EXPLAIN as JSON) and the time of each timed run.</summary>
public sealed record SearchRunReadModel(
    IReadOnlyList<NearestRecordReadModel> Rows, string PlanJson, IReadOnlyList<double> RunsMilliseconds);
