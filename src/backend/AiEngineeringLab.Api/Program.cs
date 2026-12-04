using AiEngineeringLab.Api.Features.Chunking;
using AiEngineeringLab.Api.Features.Health;
using AiEngineeringLab.Api.Features.TextEmbeddings;
using AiEngineeringLab.Api.Features.Tokenization;
using AiEngineeringLab.Api.Features.VectorDatabase;
using AiEngineeringLab.Api.Features.Vectorization;

var builder = WebApplication.CreateBuilder(args);

// LAB-003 calls a local Ollama. Nothing is contacted at startup, so the other labs work without it.
builder.Services.AddTextEmbeddings(builder.Configuration);
// LAB-004 uses a local PostgreSQL with pgvector and Ollama. Neither is contacted at startup either.
builder.Services.AddVectorDatabase(builder.Configuration);

var app = builder.Build();

// Each feature slice registers its own endpoints.
app.MapHealthEndpoints();
app.MapChunkingEndpoints();
app.MapTokenizationEndpoints();
app.MapVectorizationEndpoints();
app.MapTextEmbeddingsEndpoints();
app.MapVectorDatabaseEndpoints();

app.Run();

// Exposed so integration tests can use WebApplicationFactory<Program>.
public partial class Program;
