using AiEngineeringLab.Infrastructure.Ollama;

namespace AiEngineeringLab.Tests.Unit.Infrastructure.Ollama;

public sealed class OllamaHttpTests
{
    [Theory]
    [InlineData("http://127.0.0.1:11434", "http://127.0.0.1:11434/", "http://127.0.0.1:11434/api/embed")]
    [InlineData("http://127.0.0.1:11434/", "http://127.0.0.1:11434/", "http://127.0.0.1:11434/api/embed")]
    [InlineData("http://proxy.test/ollama", "http://proxy.test/ollama/", "http://proxy.test/ollama/api/embed")]
    // An escaped slash stays escaped, and the slash goes at the end of the path, not after the query.
    [InlineData("http://proxy.test/a%2Fb", "http://proxy.test/a%2Fb/", "http://proxy.test/a%2Fb/api/embed")]
    [InlineData("http://proxy.test/x?k=v", "http://proxy.test/x/?k=v", "http://proxy.test/x/api/embed")]
    public void OllamaBaseUrl_AlwaysEndsWithASlash_SoItsPathIsKept(string configured, string expected, string embedUrl)
    {
        var baseAddress = OllamaHttp.WithTrailingSlash(new Uri(configured));

        Assert.Equal(expected, baseAddress.AbsoluteUri);
        Assert.Equal(embedUrl, new Uri(baseAddress, "api/embed").AbsoluteUri);
    }
}
