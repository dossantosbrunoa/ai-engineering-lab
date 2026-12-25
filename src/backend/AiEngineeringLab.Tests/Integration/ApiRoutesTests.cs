using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace AiEngineeringLab.Tests.Integration;

/// <summary>The public routes of the API. The frontend, the experiments and the documentation depend on them.</summary>
public sealed class ApiRoutesTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public void TheApi_HasExactlyTheseRoutes()
    {
        var routes = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .SelectMany(endpoint => endpoint.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods
                .Select(method => $"{method} /{endpoint.RoutePattern.RawText!.TrimStart('/')}"));

        Assert.Equal(
            [
                "GET /api/health",
                "POST /api/labs/chunking/run",
                "POST /api/labs/hybrid-search/search",
                "POST /api/labs/hybrid-search/seed/cancel",
                "POST /api/labs/hybrid-search/seed/progress",
                "POST /api/labs/hybrid-search/seed/start",
                "POST /api/labs/hybrid-search/setup",
                "POST /api/labs/hybrid-search/status",
                "POST /api/labs/language-model-inference/run",
                "POST /api/labs/text-embeddings/run",
                "POST /api/labs/token-embeddings/compare-rows",
                "POST /api/labs/token-embeddings/run-layers",
                "POST /api/labs/token-embeddings/tokenize",
                "POST /api/labs/tokenization/run",
                "POST /api/labs/vector-search/search",
                "POST /api/labs/vector-search/seed/cancel",
                "POST /api/labs/vector-search/seed/progress",
                "POST /api/labs/vector-search/seed/start",
                "POST /api/labs/vector-search/setup",
                "POST /api/labs/vector-search/status",
                "POST /api/labs/vectorization/run",
            ],
            routes.Order(StringComparer.Ordinal));
    }
}
