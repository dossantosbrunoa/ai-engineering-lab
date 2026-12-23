using AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;

namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Infrastructure.Files;

/// <summary>
/// The model files cannot be used: MODEL_FILES_MISSING with the missing file names, or MODEL_FILES_INVALID with
/// a stable reason (config, tokenizer, header, dtype, shape, offset, size). The message is for the log only and
/// never contains the learner's text.
/// </summary>
public sealed class ModelFilesException : Exception
{
    private ModelFilesException(string code, string message, string? reason, IReadOnlyList<string>? files)
        : base(message)
    {
        Code = code;
        Reason = reason;
        Files = files;
    }

    public string Code { get; }

    public string? Reason { get; }

    public IReadOnlyList<string>? Files { get; }

    public static ModelFilesException Missing(IReadOnlyList<string> files) =>
        new(TokenEmbeddingsErrorCodes.ModelFilesMissing, $"Missing model files: {string.Join(", ", files)}", null, files);

    public static ModelFilesException Invalid(string reason, string message) =>
        new(TokenEmbeddingsErrorCodes.ModelFilesInvalid, message, reason, null);

    public static class Reasons
    {
        public const string Config = "config";
        public const string Tokenizer = "tokenizer";
        public const string Header = "header";
        public const string DType = "dtype";
        public const string Shape = "shape";
        public const string Offset = "offset";
        public const string Size = "size";
    }
}
