using System.Net;
using Termorai.Constants;
using Shouldly;
using Xunit;

namespace Termorai.AiServices;

public class LocalAiResponseClassifierTests
{
    [Theory]
    [InlineData(HttpStatusCode.GatewayTimeout, ExceptionCodes.LocalAiService.Timeout, true)]
    [InlineData(HttpStatusCode.RequestTimeout, ExceptionCodes.LocalAiService.Timeout, true)]
    [InlineData(HttpStatusCode.ServiceUnavailable, ExceptionCodes.LocalAiService.Unavailable, true)]
    [InlineData(HttpStatusCode.TooManyRequests, ExceptionCodes.LocalAiService.Unavailable, true)]
    [InlineData(HttpStatusCode.InternalServerError, ExceptionCodes.LocalAiService.Unavailable, true)]
    [InlineData(HttpStatusCode.UnprocessableEntity, ExceptionCodes.LocalAiService.UnprocessableDocument, false)]
    [InlineData(HttpStatusCode.UnsupportedMediaType, ExceptionCodes.LocalAiService.UnprocessableDocument, false)]
    [InlineData(HttpStatusCode.RequestEntityTooLarge, ExceptionCodes.LocalAiService.UnprocessableDocument, false)]
    [InlineData(HttpStatusCode.BadRequest, ExceptionCodes.LocalAiService.InvalidResponse, false)]
    public void Status_codes_map_to_a_stored_failure(HttpStatusCode statusCode, string code, bool isTransient)
    {
        var failure = LocalAiResponseClassifier.Classify(statusCode);

        failure.Code.ShouldBe(code);
        failure.IsTransient.ShouldBe(isTransient);
    }
}
