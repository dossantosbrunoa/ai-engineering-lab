using AiEngineeringLab.Api.Features.Chunking.Endpoints;
using AiEngineeringLab.Api.Features.Health.Endpoints;
using AiEngineeringLab.Api.Features.HybridSearch.Endpoints;
using AiEngineeringLab.Api.Features.LanguageModelInference.Endpoints;
using AiEngineeringLab.Api.Features.TextEmbeddings.Endpoints;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Endpoints;
using AiEngineeringLab.Api.Features.Tokenization.Endpoints;
using AiEngineeringLab.Api.Features.VectorSearch.Endpoints;
using AiEngineeringLab.Api.Features.Vectorization.Endpoints;

var builder = WebApplication.CreateBuilder(args);

// These labs only calculate: they use no resource outside the API process.
builder.Services.AddChunking();
builder.Services.AddVectorization();
builder.Services.AddTokenization();
// LAB-003 calls a local Ollama. Nothing is contacted at startup, so the other labs work without it.
builder.Services.AddTextEmbeddings(builder.Configuration);
// LAB-004 uses a local PostgreSQL with pgvector and Ollama. Neither is contacted at startup either.
builder.Services.AddVectorSearch(builder.Configuration);
// LAB-005 uses the same PostgreSQL (its own schema) and Ollama. Neither is contacted at startup either.
builder.Services.AddHybridSearch(builder.Configuration);
// LAB-007 reads the Qwen3-0.6B-Base files from a local folder (ADR-010). Nothing is read at startup either.
builder.Services.AddTokenEmbeddings(builder.Configuration);
// LAB-008 generates text with a local Ollama (ADR-012). Nothing is contacted at startup either.
builder.Services.AddLanguageModelInference(builder.Configuration);

var app = builder.Build();

// Each feature slice registers its own endpoints.
app.MapHealthEndpoints();
app.MapChunkingEndpoints();
app.MapTokenizationEndpoints();
app.MapVectorizationEndpoints();
app.MapTextEmbeddingsEndpoints();
app.MapVectorSearchEndpoints();
app.MapHybridSearchEndpoints();
app.MapTokenEmbeddingsEndpoints();
app.MapLanguageModelInferenceEndpoints();

app.Run();

// Exposed so integration tests can use WebApplicationFactory<Program>.
public partial class Program;
