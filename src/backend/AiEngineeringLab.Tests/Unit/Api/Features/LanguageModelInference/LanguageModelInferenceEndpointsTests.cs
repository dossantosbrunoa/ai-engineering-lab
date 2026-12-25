using AiEngineeringLab.Api.Features.LanguageModelInference;
using AiEngineeringLab.Application.UseCases.LanguageModelInference;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Tests.Unit.Api.Features.LanguageModelInference;

/// <summary>The settings the service registration checks at start-up, without starting the API.</summary>
public sealed class LanguageModelInferenceEndpointsTests
{
    [Theory]
    [InlineData("LanguageModelInference:Model", " ", "Model")]
    [InlineData("LanguageModelInference:Timeout", "00:00:00", "Timeout")]
    public void InvalidSettings_AreRefused(string key, string value, string named)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [key] = value })
            .Build();
        using var provider = new ServiceCollection().AddLanguageModelInference(configuration).BuildServiceProvider();

        var error = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IOptions<LanguageModelInferenceSettings>>().Value);
        Assert.Contains(error.Failures, failure => failure.Contains(named, StringComparison.Ordinal));
    }

    [Fact]
    public void TheDefaultSettings_AreValid()
    {
        var configuration = new ConfigurationBuilder().Build();
        using var provider = new ServiceCollection().AddLanguageModelInference(configuration).BuildServiceProvider();

        Assert.Equal("qwen3:4b", provider.GetRequiredService<IOptions<LanguageModelInferenceSettings>>().Value.Model);
    }
}
