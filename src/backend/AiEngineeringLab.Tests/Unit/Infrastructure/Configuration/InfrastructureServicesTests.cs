using AiEngineeringLab.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Tests.Unit.Infrastructure.Configuration;

/// <summary>The options the service registration checks at start-up, without starting the API.</summary>
public sealed class InfrastructureServicesTests
{
    [Theory]
    [InlineData("LanguageModelInference:OllamaBaseUrl", "relative/path", "OllamaBaseUrl")]
    public void InvalidOptions_AreRefused(string key, string value, string named)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [key] = value })
            .Build();
        using var provider = new ServiceCollection().AddInfrastructure(configuration).BuildServiceProvider();

        var error = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IOptions<LanguageModelInferenceOptions>>().Value);
        Assert.Contains(error.Failures, failure => failure.Contains(named, StringComparison.Ordinal));
    }

    [Fact]
    public void TheDefaultOptions_AreValid()
    {
        var configuration = new ConfigurationBuilder().Build();
        using var provider = new ServiceCollection().AddInfrastructure(configuration).BuildServiceProvider();

        Assert.Equal("qwen3:4b", provider.GetRequiredService<IOptions<LanguageModelInferenceOptions>>().Value.Model);
    }
}
