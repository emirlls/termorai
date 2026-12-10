import httpx
import pytest

from app.ollama_client import (
    LocalModelAnswerCutOff,
    LocalModelBadResponse,
    LocalModelTimeout,
    LocalModelUnavailable,
    OllamaClient,
    strip_thinking,
)
from tests.conftest import FakeOllama, ollama_answer, ollama_embeddings


async def test_a_chat_sends_the_cpu_friendly_options(make_client) -> None:
    fake = FakeOllama(ollama_answer("Merhaba"))
    client = make_client(fake)

    answer = await client.chat([{"role": "user", "content": "Selam"}], temperature=0.3)

    assert answer == "Merhaba"
    request = fake.requests[0]
    assert request["think"] is False  # the default model is hybrid: thinking stays off
    assert request["stream"] is False
    assert request["keep_alive"] == "30m"
    assert request["options"] == {"temperature": 0.3, "num_ctx": 8192, "num_predict": 3072}
    assert "format" not in request


async def test_thinking_is_turned_off_for_hybrid_models(settings) -> None:
    from dataclasses import replace

    import httpx

    from app.ollama_client import OllamaClient

    fake = FakeOllama(ollama_answer("Cevap"))
    client = OllamaClient(replace(settings, think=False), transport=httpx.MockTransport(fake))

    await client.chat([{"role": "user", "content": "x"}], temperature=0)

    assert fake.requests[0]["think"] is False


async def test_the_thread_count_is_sent_to_chat_and_embedding_calls(settings) -> None:
    from dataclasses import replace

    fake = FakeOllama(ollama_answer("Cevap"), ollama_embeddings([1.0]))
    client = OllamaClient(replace(settings, num_thread=4), transport=httpx.MockTransport(fake))

    await client.chat([{"role": "user", "content": "x"}], temperature=0)
    await client.embed(["x"])

    assert fake.requests[0]["options"]["num_thread"] == 4
    assert fake.requests[1]["options"] == {"num_ctx": 2048, "num_thread": 4}


async def test_reasoning_blocks_are_removed(make_client) -> None:
    client = make_client(FakeOllama(ollama_answer("<think>\nhmm\n</think>\n\nCevap")))

    assert await client.chat([{"role": "user", "content": "x"}], temperature=0) == "Cevap"


def test_an_unterminated_reasoning_block_leaves_nothing() -> None:
    assert strip_thinking("<think>uzun bir düşünce") == ""


@pytest.mark.parametrize(
    ("response", "error"),
    [
        (httpx.Response(404, json={"error": "model not found"}), LocalModelUnavailable),
        (httpx.Response(500), LocalModelUnavailable),
        (httpx.Response(400), LocalModelBadResponse),
        (httpx.Response(200, text="not json"), LocalModelBadResponse),
        (httpx.Response(200, json={"message": {}}), LocalModelBadResponse),
        (ollama_answer("<think>only thinking</think>"), LocalModelBadResponse),
    ],
)
async def test_runtime_failures_map_to_retryable_or_final_errors(make_client, response, error) -> None:
    client = make_client(FakeOllama(response))

    with pytest.raises(error):
        await client.chat([{"role": "user", "content": "x"}], temperature=0)


async def test_network_failures_are_unavailable_or_timeout(make_client) -> None:
    def refuse(request: httpx.Request) -> httpx.Response:
        raise httpx.ConnectError("refused", request=request)

    def stall(request: httpx.Request) -> httpx.Response:
        raise httpx.ReadTimeout("slow", request=request)

    with pytest.raises(LocalModelUnavailable):
        await make_client(FakeOllama(refuse)).chat([{"role": "user", "content": "x"}], temperature=0)
    with pytest.raises(LocalModelTimeout):
        await make_client(FakeOllama(stall)).chat([{"role": "user", "content": "x"}], temperature=0)


async def test_readiness_requires_the_configured_models(make_client) -> None:
    assert await make_client(FakeOllama()).missing_models() == []


async def test_readiness_names_a_model_that_was_not_pulled(settings) -> None:
    def tags(request: httpx.Request) -> httpx.Response:
        return httpx.Response(200, json={"models": [{"name": "qwen3:4b"}]})

    client = OllamaClient(settings, transport=httpx.MockTransport(tags))

    assert await client.missing_models() == ["qwen3-embedding:0.6b"]


async def test_embeddings_use_the_embedding_model_with_a_small_context(make_client) -> None:
    fake = FakeOllama(ollama_embeddings([0.1, 0.2]))

    vectors = await make_client(fake).embed(["ASP.NET Core"])

    assert vectors == [[0.1, 0.2]]
    assert fake.requests[0]["model"] == "qwen3-embedding:0.6b"
    assert fake.requests[0]["input"] == ["ASP.NET Core"]
    assert fake.requests[0]["truncate"] is True
    assert fake.requests[0]["options"] == {"num_ctx": 2048}


async def test_an_embedding_answer_without_vectors_is_a_bad_response(make_client) -> None:
    with pytest.raises(LocalModelBadResponse):
        await make_client(FakeOllama(httpx.Response(200, json={"embeddings": "x"}))).embed(["a"])


def ollama_cut_off_answer(content: str) -> httpx.Response:
    return httpx.Response(
        200,
        json={"model": "qwen3:4b", "message": {"role": "assistant", "content": content}, "done_reason": "length"},
    )


async def test_a_structured_answer_cut_off_at_the_output_limit_is_reported(make_client) -> None:
    client = make_client(FakeOllama(ollama_cut_off_answer('{"fullName": "Ay')))

    with pytest.raises(LocalModelAnswerCutOff):
        await client.chat([{"role": "user", "content": "x"}], temperature=0, json_schema={"type": "object"})


async def test_a_plain_answer_cut_off_at_the_output_limit_is_still_returned(make_client) -> None:
    client = make_client(FakeOllama(ollama_cut_off_answer("Uzun bir yanıtın başı")))

    assert await client.chat([{"role": "user", "content": "x"}], temperature=0) == "Uzun bir yanıtın başı"
