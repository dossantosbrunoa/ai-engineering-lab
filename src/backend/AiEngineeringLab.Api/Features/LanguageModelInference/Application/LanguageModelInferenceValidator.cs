using AiEngineeringLab.Api.Features.LanguageModelInference.Domain;
using AiEngineeringLab.Api.Features.LanguageModelInference.Endpoints;
using AiEngineeringLab.Application.Errors;
using static AiEngineeringLab.Api.Features.LanguageModelInference.Domain.LanguageModelInferenceErrorCodes;

namespace AiEngineeringLab.Api.Features.LanguageModelInference.Application;

/// <summary>
/// Checks a request against the bounds of the LAB-008 specification and returns every problem at once. The text is
/// never changed: no trimming, normalization or translation.
/// </summary>
public static class LanguageModelInferenceValidator
{
    public const int MaxTextLength = 300;

    public const double MinTemperature = 0.1;
    public const double MaxTemperature = 1.0;

    public const long MinSeed = 0;
    public const long MaxSeed = int.MaxValue;

    public const int MinNewTokens = 1;
    public const int MaxNewTokens = 16;

    public static (InferenceInput? Input, IReadOnlyList<LabError> Errors) Validate(LanguageModelInferenceRequest request)
    {
        var errors = new List<LabError>();

        if (ValidateText(request.Text) is { } textError) errors.Add(textError);

        var selection = request.Selection;
        var isSampling = selection == InferenceInput.Sampling;
        if (selection is not (InferenceInput.Greedy or InferenceInput.Sampling))
        {
            errors.Add(new(SelectionUnsupported, "selection"));
        }

        // Temperature and seed belong to sampling only; greedy selection ignores whatever was sent.
        if (isSampling)
        {
            if (!IsAllowedTemperature(request.Temperature))
            {
                errors.Add(new(TemperatureOutOfRange, "temperature", new Dictionary<string, object>
                {
                    ["min"] = MinTemperature,
                    ["max"] = MaxTemperature,
                }));
            }

            if (request.Seed is not { } seed || seed < MinSeed || seed > MaxSeed)
            {
                errors.Add(new(SeedOutOfRange, "seed", new Dictionary<string, object>
                {
                    ["min"] = MinSeed,
                    ["max"] = MaxSeed,
                }));
            }
        }

        if (request.MaxNewTokens is not { } maxNewTokens ||
            maxNewTokens < MinNewTokens || maxNewTokens > MaxNewTokens)
        {
            errors.Add(new(MaxNewTokensOutOfRange, "maxNewTokens", new Dictionary<string, object>
            {
                ["min"] = MinNewTokens,
                ["max"] = MaxNewTokens,
            }));
        }

        if (errors.Count > 0) return (null, errors);

        var input = isSampling
            ? new InferenceInput(request.Text!, selection!, Math.Round(request.Temperature!.Value, 1), request.Seed, request.MaxNewTokens!.Value)
            : new InferenceInput(request.Text!, selection!, null, null, request.MaxNewTokens!.Value);
        return (input, []);
    }

    private static LabError? ValidateText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return new(TextRequired, "text");

        if (text.Length > MaxTextLength)
        {
            return new(TextTooLong, "text", new Dictionary<string, object>
            {
                ["max"] = MaxTextLength,
                ["actual"] = text.Length,
            });
        }

        return HasLoneSurrogate(text) ? new(InvalidText, "text") : null;
    }

    /// <summary>0.1 to 1.0 in steps of 0.1. A tiny tolerance accepts values such as 0.30000000000000004.</summary>
    private static bool IsAllowedTemperature(double? temperature)
    {
        if (temperature is not { } value || !double.IsFinite(value)) return false;
        var tenths = value * 10;
        return Math.Abs(tenths - Math.Round(tenths)) < 1e-9 &&
            value >= MinTemperature - 1e-9 &&
            value <= MaxTemperature + 1e-9;
    }

    /// <summary>True when the text has half of a UTF-16 pair without its other half, which is not a character.</summary>
    public static bool HasLoneSurrogate(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                i++; // A valid pair.
                continue;
            }

            if (char.IsSurrogate(text[i])) return true;
        }

        return false;
    }
}
