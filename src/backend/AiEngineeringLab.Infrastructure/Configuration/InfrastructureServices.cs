using AiEngineeringLab.Application.Database;
using AiEngineeringLab.Application.UseCases.LanguageModelInference;
using AiEngineeringLab.Application.UseCases.TextEmbeddings;
using AiEngineeringLab.Application.UseCases.TokenEmbeddings;
using AiEngineeringLab.Application.UseCases.VectorSearch;
using AiEngineeringLab.Domain.TokenEmbeddings;
using AiEngineeringLab.Infrastructure.Files.Qwen3;
using AiEngineeringLab.Infrastructure.Files.Wikipedia.VectorSearch;
using AiEngineeringLab.Infrastructure.Ollama;
using AiEngineeringLab.Infrastructure.PostgreSql;
using AiEngineeringLab.Infrastructure.PostgreSql.VectorSearch;
using AiEngineeringLab.Infrastructure.PostgreSql.VectorSearch.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Pgvector.EntityFrameworkCore;

namespace AiEngineeringLab.Infrastructure.Configuration;

/// <summary>
/// Registers what implements the interfaces of Application. Nothing is contacted or read here, so every lab works without
/// the resources of the others.
/// </summary>
public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        AddTextEmbeddings(services, configuration.GetSection(TextEmbeddingsSettings.SectionName));
        AddLanguageModelInference(services, configuration.GetSection(LanguageModelInferenceSettings.SectionName));
        AddTokenEmbeddings(services, configuration.GetSection(TokenEmbeddingsSettings.SectionName));
        services.AddSingleton<IDatabaseFailureClassifier, DatabaseFailureClassifier>();
        AddVectorSearch(services, configuration.GetSection(VectorSearchSettings.SectionName));
        return services;
    }

    private static void AddTextEmbeddings(IServiceCollection services, IConfigurationSection section)
    {
        services.Configure<TextEmbeddingsOptions>(section);
        services.AddHttpClient<ITextEmbeddingsOllamaClient, TextEmbeddingsOllamaClient>((provider, httpClient) =>
            OllamaHttp.Configure(httpClient, provider.GetRequiredService<IOptions<TextEmbeddingsOptions>>().Value.OllamaBaseUrl));
    }

    private static void AddLanguageModelInference(IServiceCollection services, IConfigurationSection section)
    {
        // The API refuses to start with an address that would fail every request without the lab's own error code. The
        // other settings of this section are checked where the lab registers its use case.
        services.AddOptions<LanguageModelInferenceOptions>()
            .Bind(section)
            .Validate(options => options.OllamaBaseUrl is { IsAbsoluteUri: true }, "LanguageModelInference:OllamaBaseUrl must be an absolute address.")
            .ValidateOnStart();
        services.AddHttpClient<ILanguageModelInferenceOllamaClient, LanguageModelInferenceOllamaClient>((provider, httpClient) =>
            OllamaHttp.Configure(httpClient, provider.GetRequiredService<IOptions<LanguageModelInferenceOptions>>().Value.OllamaBaseUrl));
    }

    private static void AddTokenEmbeddings(IServiceCollection services, IConfigurationSection section)
    {
        services.Configure<TokenEmbeddingsOptions>(section);
        // Tests replace the checkpoint shape with the one of their tiny checkpoint.
        services.TryAddSingleton(ModelSpec.Qwen3_0_6B_Base);
        services.AddSingleton<IModelHolder, ModelHolder>();
    }

    private static void AddVectorSearch(IServiceCollection services, IConfigurationSection section)
    {
        services.Configure<VectorSearchOptions>(section);
        services.AddSingleton<VectorSearchDataSource>();
        services.AddDbContext<VectorSearchDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<VectorSearchDataSource>().DataSource, npgsql => npgsql.UseVector()));
        services.AddScoped<IVectorSearchDatabase, VectorSearchDatabase>();
        services.AddScoped<IVectorRecordsRepository, VectorRecordsRepository>();
        services.AddScoped<IVectorIndexBuildsRepository, VectorIndexBuildsRepository>();
        services.AddSingleton<ICorpusReader, CorpusReader>();
        services.AddHttpClient<IVectorSearchOllamaClient, VectorSearchOllamaClient>((provider, httpClient) =>
            OllamaHttp.Configure(httpClient, provider.GetRequiredService<IOptions<VectorSearchOptions>>().Value.OllamaBaseUrl));
    }
}
