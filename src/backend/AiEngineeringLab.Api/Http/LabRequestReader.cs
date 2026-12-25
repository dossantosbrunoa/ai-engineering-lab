using System.Text.Json;
using AiEngineeringLab.Application.Errors;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Http;

/// <summary>
/// Reads the JSON body of a lab request. The body is read manually so malformed JSON and oversized bodies
/// return the same stable error contract as validation errors, instead of an empty framework 400.
/// </summary>
public static class LabRequestReader
{
    /// <summary>
    /// Returns the request, or the problem to send back: 400 when the body cannot be read, 413 when it is
    /// larger than <paramref name="maxBodyBytes"/>. Exactly one of the two values is not null.
    /// </summary>
    public static async Task<(T? Request, IResult? Problem)> ReadAsync<T>(
        HttpRequest httpRequest,
        IOptions<JsonOptions> jsonOptions,
        long maxBodyBytes,
        string invalidRequestTitle,
        CancellationToken cancellationToken)
        where T : class
    {
        if (httpRequest.ContentLength > maxBodyBytes) return (null, TooLarge());

        // Without a Content-Length header, the server enforces the limit while the body is read.
        var bodySizeFeature = httpRequest.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (bodySizeFeature is { IsReadOnly: false })
        {
            bodySizeFeature.MaxRequestBodySize = maxBodyBytes;
        }

        try
        {
            var request = await JsonSerializer.DeserializeAsync<T>(
                httpRequest.Body, jsonOptions.Value.SerializerOptions, cancellationToken);

            // The JSON value null can be read, but it is not a request.
            return request is null ? (null, Invalid(invalidRequestTitle)) : (request, null);
        }
        catch (JsonException)
        {
            return (null, Invalid(invalidRequestTitle));
        }
        catch (BadHttpRequestException exception) when (exception.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return (null, TooLarge());
        }
    }

    private static IResult Invalid(string title) =>
        LabProblems.Validation(StatusCodes.Status400BadRequest, title, [new LabError(LabProblems.InvalidRequestCode)]);

    private static IResult TooLarge() =>
        LabProblems.Validation(
            StatusCodes.Status413PayloadTooLarge, "Request body too large", [new LabError(LabProblems.InvalidRequestCode)]);
}
