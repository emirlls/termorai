using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Termorai.AiServices.Models;
using Termorai.Constants;
using Shouldly;
using Xunit;

namespace Termorai.AiServices;

public class LocalAiEmbeddingProviderTests
{
    private static readonly EmbeddingRequest Request = new(EmbeddingConstants.QueryInputType, ["C#", "Docker"]);

    private static LocalAiEmbeddingProvider Provider(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        return new LocalAiEmbeddingProvider(new HttpClient(new StubHandler(respond)) { BaseAddress = new Uri("http://localhost:8000/") });
    }

    private static HttpResponseMessage Json(object body, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        var json = body as string ?? JsonSerializer.Serialize(body, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        return new HttpResponseMessage(statusCode) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }

    private static float[] Vector(int dimensions = EmbeddingConstants.Dimensions) =>
        Enumerable.Range(0, dimensions).Select(i => i == 0 ? 1f : 0f).ToArray();

    [Fact]
    public async Task Vectors_are_returned_in_input_order_and_the_request_uses_the_contract()
    {
        string? body = null;
        var provider = Provider(request =>
        {
            request.RequestUri!.AbsolutePath.ShouldBe("/" + LocalAiServiceConstants.EmbeddingsPath);
            body = request.Content!.ReadAsStringAsync().Result;
            return Json(new { model = "qwen3-embedding:0.6b", inputVersion = "requirement-query-v1", dimensions = 1024, embeddings = new[] { Vector(), Vector() } });
        });

        var result = await provider.EmbedAsync(Request);

        result.Succeeded.ShouldBeTrue();
        result.ModelName.ShouldBe("qwen3-embedding:0.6b");
        result.InputVersion.ShouldBe("requirement-query-v1");
        result.Vectors!.Count.ShouldBe(2);
        body.ShouldBe("{\"inputType\":\"query\",\"inputs\":[\"C#\",\"Docker\"]}");
    }

    [Fact]
    public async Task The_model_info_is_read_without_inference()
    {
        var provider = Provider(request =>
        {
            request.Method.ShouldBe(HttpMethod.Get);
            request.RequestUri!.AbsolutePath.ShouldBe("/" + LocalAiServiceConstants.EmbeddingInfoPath);
            return Json(new { model = "qwen3-embedding:0.6b", inputVersion = "requirement-query-v1", dimensions = 1024 });
        });

        var info = await provider.GetModelAsync();

        info.Succeeded.ShouldBeTrue();
        info.ModelName.ShouldBe("qwen3-embedding:0.6b");
        info.InputVersion.ShouldBe("requirement-query-v1");
    }

    [Fact]
    public async Task A_model_of_another_dimension_is_rejected()
    {
        var info = await Provider(_ => Json(new { model = "other", inputVersion = "v1", dimensions = 768 })).GetModelAsync();

        info.Failure.ShouldBe(LocalAiResponseClassifier.InvalidResponse);
    }

    public static TheoryData<string> UnusableAnswers() => new()
    {
        "not json",
        "null",
        JsonSerializer.Serialize(new { model = "m", inputVersion = "v", dimensions = 1024, embeddings = new[] { Vector() } }),
        JsonSerializer.Serialize(new { model = "m", inputVersion = "v", dimensions = 2, embeddings = new[] { Vector(2), Vector(2) } }),
        JsonSerializer.Serialize(new { model = "", inputVersion = "v", dimensions = 1024, embeddings = new[] { Vector(), Vector() } }),
        JsonSerializer.Serialize(new { model = "m", dimensions = 1024, embeddings = new[] { Vector(), Vector() } }),
        "{\"model\":\"m\",\"inputVersion\":\"v\",\"dimensions\":1024,\"embeddings\":[null,null]}"
    };

    [Theory]
    [MemberData(nameof(UnusableAnswers))]
    public async Task Unusable_answers_are_invalid_responses(string json)
    {
        var result = await Provider(_ => Json(json)).EmbedAsync(Request);

        result.Failure.ShouldBe(LocalAiResponseClassifier.InvalidResponse);
    }

    [Fact]
    public async Task Network_errors_timeouts_and_a_missing_model_are_transient()
    {
        (await Provider(_ => throw new HttpRequestException("refused")).EmbedAsync(Request)).Failure.ShouldBe(LocalAiResponseClassifier.Unavailable);
        (await Provider(_ => throw new TaskCanceledException("timeout")).EmbedAsync(Request)).Failure.ShouldBe(LocalAiResponseClassifier.Timeout);
        (await Provider(_ => Json("{}", HttpStatusCode.ServiceUnavailable)).EmbedAsync(Request)).Failure!.IsTransient.ShouldBeTrue();
        (await Provider(_ => Json("{}", HttpStatusCode.ServiceUnavailable)).GetModelAsync()).Failure!.IsTransient.ShouldBeTrue();
        (await Provider(_ => Json("{}", HttpStatusCode.UnprocessableEntity)).EmbedAsync(Request)).Failure!.IsTransient.ShouldBeFalse();
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(respond(request));
        }
    }
}
