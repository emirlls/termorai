"""Service settings, read once from the environment.

Every value has a default sized for a CPU-only VDS (about 6 cores and 8 GB RAM) running a small quantized model
through Ollama. Contract text must never leave the server, so the runtime address has to be local or private.
"""

from __future__ import annotations

from dataclasses import dataclass
from functools import lru_cache
import ipaddress
import os
from urllib.parse import urlparse

# Qwen3 1.7B (Apache-2.0), Q4_K_M: ~1.4 GB, about twice as fast as the 4B model on a CPU-only server. It is a hybrid
# model, so thinking stays off by default. Better quality, slower: qwen3:4b-instruct-2507-q4_K_M.
DEFAULT_MODEL = "qwen3:1.7b"
# Qwen3 Embedding 0.6B (Apache-2.0): multilingual (Turkish included), 1024 dimensions, ~0.6 GB, fast enough on CPU.
DEFAULT_EMBEDDING_MODEL = "qwen3-embedding:0.6b"
LOCAL_HOST_NAMES = {"localhost", "ollama", "host.docker.internal"}
LOCAL_HOST_SUFFIXES = (".internal", ".local", ".localhost")


@dataclass(frozen=True)
class Settings:
    base_url: str = "http://127.0.0.1:11434"
    model: str = DEFAULT_MODEL
    # The whole request budget (queue wait, inference and one repair attempt). Must stay below the API's
    # Ai:ChatTimeoutSeconds / Ai:ContractExtractTimeoutSeconds so the API sees a clean 504 instead of its own timeout.
    timeout_seconds: float = 840
    connect_timeout_seconds: float = 5
    # Sent to Ollama only when set. Hybrid models (qwen3:1.7b, qwen3:4b) need false: "thinking" multiplies CPU
    # time and breaks structured output. Instruct models have no thinking mode and ignore false.
    think: bool | None = False
    num_ctx: int = 8192
    num_predict: int = 3072
    keep_alive: str = "30m"
    # CPU threads per generation, sent to Ollama only when set. Match it to the cores the Ollama container may use.
    num_thread: int | None = None
    # One generation at a time: parallel requests on a CPU only slow each other down and double KV-cache memory.
    max_concurrency: int = 1
    # Contract passages sent to the model in one extraction or answer; what does not fit is reported as truncated.
    max_prompt_characters: int = 12_000
    # Embeddings are single passages (one chunk or one question); a small context keeps memory low.
    embedding_model: str = DEFAULT_EMBEDDING_MODEL
    embedding_num_ctx: int = 2048


class SettingsError(ValueError):
    """Raised when the environment holds an invalid setting."""


def validate_local_url(value: str) -> str:
    parsed = urlparse(value)
    if parsed.scheme not in {"http", "https"} or not parsed.hostname:
        raise SettingsError("LOCAL_LLM_BASE_URL must be an HTTP(S) URL of a local runtime")

    host = parsed.hostname.lower()
    try:
        address = ipaddress.ip_address(host)
        is_local = address.is_private or address.is_loopback or address.is_link_local
    except ValueError:
        is_local = host in LOCAL_HOST_NAMES or host.endswith(LOCAL_HOST_SUFFIXES)

    if not is_local:
        raise SettingsError("LOCAL_LLM_BASE_URL must point to a loopback or private-network runtime")
    return value.rstrip("/")


def _number(name: str, default: float, minimum: float, maximum: float) -> float:
    raw = os.getenv(name, "").strip()
    if not raw:
        return default
    try:
        value = float(raw)
    except ValueError as exception:
        raise SettingsError(f"{name} must be a number") from exception
    if not minimum <= value <= maximum:
        raise SettingsError(f"{name} must be between {minimum:g} and {maximum:g}")
    return value


def _optional_integer(name: str, minimum: int, maximum: int) -> int | None:
    if not os.getenv(name, "").strip():
        return None
    value = _number(name, minimum, minimum, maximum)
    if not value.is_integer():
        raise SettingsError(f"{name} must be a whole number")
    return int(value)


def _flag(name: str, default: bool | None) -> bool | None:
    raw = os.getenv(name, "").strip().lower()
    if not raw:
        return default
    if raw in {"1", "true", "yes", "on"}:
        return True
    if raw in {"0", "false", "no", "off"}:
        return False
    raise SettingsError(f"{name} must be true or false")


def load_settings() -> Settings:
    defaults = Settings()
    return Settings(
        base_url=validate_local_url(os.getenv("LOCAL_LLM_BASE_URL", "").strip() or defaults.base_url),
        model=os.getenv("LOCAL_LLM_MODEL", "").strip() or defaults.model,
        timeout_seconds=_number("LOCAL_LLM_TIMEOUT_SECONDS", defaults.timeout_seconds, 10, 3_600),
        connect_timeout_seconds=defaults.connect_timeout_seconds,
        think=_flag("LOCAL_LLM_THINK", defaults.think),
        num_ctx=int(_number("LOCAL_LLM_NUM_CTX", defaults.num_ctx, 2_048, 32_768)),
        num_predict=int(_number("LOCAL_LLM_NUM_PREDICT", defaults.num_predict, 256, 8_192)),
        keep_alive=os.getenv("LOCAL_LLM_KEEP_ALIVE", "").strip() or defaults.keep_alive,
        num_thread=_optional_integer("LOCAL_LLM_NUM_THREAD", 1, 64),
        max_concurrency=int(_number("LOCAL_LLM_MAX_CONCURRENCY", defaults.max_concurrency, 1, 4)),
        max_prompt_characters=int(
            _number("CONTRACT_MAX_PROMPT_CHARACTERS", defaults.max_prompt_characters, 2_000, 48_000)
        ),
        embedding_model=os.getenv("LOCAL_EMBEDDING_MODEL", "").strip() or defaults.embedding_model,
        embedding_num_ctx=int(_number("LOCAL_EMBEDDING_NUM_CTX", defaults.embedding_num_ctx, 512, 8_192)),
    )


@lru_cache
def get_settings() -> Settings:
    return load_settings()
