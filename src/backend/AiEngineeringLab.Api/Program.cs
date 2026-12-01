using AiEngineeringLab.Api.Features.Chunking;
using AiEngineeringLab.Api.Features.Health;
using AiEngineeringLab.Api.Features.Tokenization;
using AiEngineeringLab.Api.Features.Vectorization;

var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

// Each feature slice registers its own endpoints.
app.MapHealthEndpoints();
app.MapChunkingEndpoints();
app.MapTokenizationEndpoints();
app.MapVectorizationEndpoints();

app.Run();

// Exposed so integration tests can use WebApplicationFactory<Program>.
public partial class Program;
