using System.Net;
using Termorai.AiServices.Models;
using Termorai.Constants;

namespace Termorai.AiServices;

/// <summary>Maps the AI service's HTTP status codes to a stored failure and whether it is worth retrying.</summary>
public static class LocalAiResponseClassifier
{
    public static AiServiceFailure Unavailable { get; } = new(ExceptionCodes.LocalAiService.Unavailable, IsTransient: true);

    public static AiServiceFailure Timeout { get; } = new(ExceptionCodes.LocalAiService.Timeout, IsTransient: true);

    public static AiServiceFailure InvalidResponse { get; } = new(ExceptionCodes.LocalAiService.InvalidResponse, IsTransient: false);

    public static AiServiceFailure Classify(HttpStatusCode statusCode)
    {
        return statusCode switch
        {
            HttpStatusCode.GatewayTimeout or HttpStatusCode.RequestTimeout => Timeout,
            HttpStatusCode.ServiceUnavailable or HttpStatusCode.BadGateway or HttpStatusCode.TooManyRequests => Unavailable,
            HttpStatusCode.UnprocessableEntity or HttpStatusCode.UnsupportedMediaType or HttpStatusCode.RequestEntityTooLarge
                => new AiServiceFailure(ExceptionCodes.LocalAiService.UnprocessableDocument, IsTransient: false),
            _ when (int)statusCode >= 500 => Unavailable,
            _ => InvalidResponse
        };
    }
}
