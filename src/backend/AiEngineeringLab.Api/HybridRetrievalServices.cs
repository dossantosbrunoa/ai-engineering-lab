using AiEngineeringLab.Application.HybridRetrieval;

namespace AiEngineeringLab.Api;

/// <summary>
/// Registers the hybrid search of the stored collection, its loading and its gate, which any lab can use. Its settings
/// are in the "HybridSearch" section, the name they had when only LAB-005 used them.
/// </summary>
public static class HybridRetrievalServices
{
    public static IServiceCollection AddHybridRetrieval(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<HybridRetrievalSettings>(configuration.GetSection(HybridRetrievalSettings.SectionName));
        services.AddSingleton<HybridRetrievalGate>();
        services.AddSingleton<SeedJob>();
        services.AddHostedService(provider => provider.GetRequiredService<SeedJob>());
        services.AddScoped<CollectionService>();
        services.AddScoped<SeedService>();
        services.AddScoped<HybridRetrievalService>();
        return services;
    }
}
