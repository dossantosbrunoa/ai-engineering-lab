using System.Text.Json.Serialization;

namespace AiEngineeringLab.Api.Features.LanguageModelInference.Infrastructure.Ollama;

// Ollama's own JSON (snake_case), as documented for POST /api/generate and observed on Ollama 0.40.19.

/// <summary>The decoding options sent with every run. Only temperature, seed and num_predict come from the learner.</summary>
public sealed record OllamaGenerateOptions(
    [property: JsonPropertyName("temperature")] double Temperature,
    [property: JsonPropertyName("seed")] long Seed,
    [property: JsonPropertyName("num_predict")] int NumPredict,
    [property: JsonPropertyName("top_k")] int TopK,
    [property: JsonPropertyName("top_p")] double TopP,
    [property: JsonPropertyName("min_p")] double MinP,
    [property: JsonPropertyName("repeat_penalty")] double RepeatPenalty,
    [property: JsonPropertyName("num_ctx")] int NumCtx);

/// <summary>
/// The whole generation request. <c>raw</c> sends the text exactly, with no chat template; <c>think</c> and
/// <c>stop</c> are never sent (LAB-008 "Inputs and parameters").
/// </summary>
public sealed record OllamaGenerateRequest(
    [property: JsonPropertyName("model")] string Model,
    [property: JsonPropertyName("prompt")] string Prompt,
    [property: JsonPropertyName("raw")] bool Raw,
    [property: JsonPropertyName("stream")] bool Stream,
    [property: JsonPropertyName("logprobs")] bool Logprobs,
    [property: JsonPropertyName("top_logprobs")] int TopLogprobs,
    [property: JsonPropertyName("options")] OllamaGenerateOptions Options);

public sealed record OllamaTokenLogprob(
    [property: JsonPropertyName("token")] string? Token,
    [property: JsonPropertyName("logprob")] double? Logprob,
    [property: JsonPropertyName("bytes")] int[]? Bytes,
    [property: JsonPropertyName("top_logprobs")] OllamaTokenLogprob[]? TopLogprobs);

public sealed record OllamaGenerateResponse(
    [property: JsonPropertyName("model")] string? Model,
    [property: JsonPropertyName("response")] string? Response,
    [property: JsonPropertyName("done")] bool? Done,
    [property: JsonPropertyName("done_reason")] string? DoneReason,
    [property: JsonPropertyName("eval_count")] int? EvalCount,
    [property: JsonPropertyName("prompt_eval_count")] int? PromptEvalCount,
    [property: JsonPropertyName("total_duration")] long? TotalDuration,
    [property: JsonPropertyName("load_duration")] long? LoadDuration,
    [property: JsonPropertyName("logprobs")] OllamaTokenLogprob[]? Logprobs);
