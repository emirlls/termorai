import pytest

from app.embedding_schemas import EmbeddingRequest
from app.embedding_service import EmbeddingService, normalize_vector
from app.ollama_client import LocalModelBadResponse
from tests.conftest import FakeOllama, ollama_embeddings, unit_vector


async def test_queries_carry_the_retrieval_instruction_and_passages_do_not(make_client) -> None:
    fake = FakeOllama(ollama_embeddings(unit_vector(0, scale=2.0)), ollama_embeddings(unit_vector(1)))
    service = EmbeddingService(make_client(fake))

    query = await service.embed(EmbeddingRequest(input_type="query", inputs=["fesih bildirimi"]))
    await service.embed(EmbeddingRequest(input_type="document", inputs=["Sözleşme 15 gün önce feshedilir."]))

    assert query[0][0] == pytest.approx(1.0)
    assert fake.requests[0]["input"][0].startswith("Instruct: ")
    assert fake.requests[1]["input"] == ["Sözleşme 15 gün önce feshedilir."]


@pytest.mark.parametrize("vector", [[1.0] * 10, [0.0] * 1024, [float("nan")] + [1.0] * 1023])
def test_invalid_vectors_are_refused(vector: list[float]) -> None:
    with pytest.raises(LocalModelBadResponse):
        normalize_vector(vector)


def test_blank_or_long_inputs_are_refused() -> None:
    with pytest.raises(ValueError):
        EmbeddingRequest(input_type="document", inputs=[" "])
    with pytest.raises(ValueError):
        EmbeddingRequest(input_type="document", inputs=["x" * 2_001])
