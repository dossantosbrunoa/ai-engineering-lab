using AiEngineeringLab.Api;
using AiEngineeringLab.Api.Features.Chunking;
using AiEngineeringLab.Api.Features.Health;
using AiEngineeringLab.Api.Features.HybridSearch;
using AiEngineeringLab.Api.Features.LanguageModelInference;
using AiEngineeringLab.Api.Features.TextEmbeddings;
using AiEngineeringLab.Api.Features.TokenEmbeddings;
using AiEngineeringLab.Api.Features.Tokenization;
using AiEngineeringLab.Api.Features.Vectorization;
using AiEngineeringLab.Api.Features.VectorSearch;
using AiEngineeringLab.Infrastructure.Configuration;

var builder = WebApplication.CreateBuilder(args);

// PostgreSQL, Ollama and the files read at runtime. None of them is contacted or read at startup.
builder.Services.AddInfrastructure(builder.Configuration);

// These labs only calculate: they use no resource outside the API process.
builder.Services.AddChunking();
builder.Services.AddVectorization();
builder.Services.AddTokenization();
// LAB-003 calls a local Ollama. Nothing is contacted at startup, so the other labs work without it.
builder.Services.AddTextEmbeddings(builder.Configuration);
// LAB-004 uses a local PostgreSQL with pgvector and Ollama. Neither is contacted at startup either.
builder.Services.AddVectorSearch(builder.Configuration);
// LAB-005 uses the hybrid search of a stored collection, with the same PostgreSQL (its own schema) and Ollama. Neither is
// contacted at startup either.
builder.Services.AddHybridRetrieval(builder.Configuration);
builder.Services.AddHybridSearch();
// LAB-007 reads the Qwen3-0.6B-Base files from a local folder (ADR-010). Nothing is read at startup either.
builder.Services.AddTokenEmbeddings(builder.Configuration);
// LAB-008 generates text with a local Ollama (ADR-012). Nothing is contacted at startup either.
builder.Services.AddLanguageModelInference(builder.Configuration);

var app = builder.Build();

// Each lab registers its own endpoints.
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
