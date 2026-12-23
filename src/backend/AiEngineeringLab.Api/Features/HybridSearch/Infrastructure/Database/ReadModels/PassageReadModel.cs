using AiEngineeringLab.Api.Features.HybridSearch.Domain;

namespace AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.ReadModels;

/// <summary>One stored passage as the lexical search reads it: its ID, its attribution and its text.</summary>
public sealed record PassageReadModel(long Id, PassageSource Source, string Content);
