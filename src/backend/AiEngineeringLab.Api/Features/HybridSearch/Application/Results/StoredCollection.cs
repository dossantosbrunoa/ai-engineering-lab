using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.Entities;

namespace AiEngineeringLab.Api.Features.HybridSearch.Application.Results;

/// <summary>
/// The stored collection, checked as a whole: complete when every expected passage is stored, from the collection's
/// corpus and model digest.
/// </summary>
public sealed record StoredCollection(CollectionInfo? Info, int StoredCount, bool Consistent)
{
    public bool Complete => Info is { } info && Consistent && StoredCount == info.ExpectedCount;
}
