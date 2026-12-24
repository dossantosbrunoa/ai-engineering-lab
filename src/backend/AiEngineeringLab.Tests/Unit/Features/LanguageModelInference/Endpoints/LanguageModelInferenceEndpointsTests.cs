using AiEngineeringLab.Api.Features.LanguageModelInference.Endpoints;
using AiEngineeringLab.Api.Features.LanguageModelInference.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Tests.Unit.Features.LanguageModelInference.Endpoints;

/// <summary>The options the service registration checks at start-up, without starting the API.</summary>
public sealed class LanguageModelInferenceEndpointsTests
{
    [Theory]
    [InlineData("LanguageModelInference:OllamaBaseUrl", "relative/path", "OllamaBaseUrl")]
    [InlineData("LanguageModelInference:Model", " ", "Model")]
    [InlineData("LanguageModelInference:Timeout", "00:00:00", "Timeout")]
    public void InvalidOptions_AreRefused(string key, string value, string named)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [key] = value })
            .Build();
        using var provider = new ServiceCollection().AddLanguageModelInference(configuration).BuildServiceProvider();

        var error = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IOptions<LanguageModelInferenceOptions>>().Value);
        Assert.Contains(error.Failures, failure => failure.Contains(named, StringComparison.Ordinal));
    }

    [Fact]
    public void TheDefaultOptions_AreValid()
    {
        var configuration = new ConfigurationBuilder().Build();
        using var provider = new ServiceCollection().AddLanguageModelInference(configuration).BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<LanguageModelInferenceOptions>>().Value;
        Assert.Equal("qwen3:4b", options.Model);
    }
}
