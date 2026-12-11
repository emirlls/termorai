"""A prompt's text or answer schema may change only together with its version string, so reports stay comparable
and every stored result names the prompt that made it. Update the pin and the version together."""

from evaluation import prompts

PINNED = {'contract-extract-v5': '4a522b7508c9ffbd', 'contract-answer-v1': '753251fc6cd00269', 'contract-passage-v1': 'ef9e5573ad4db289'}


def test_every_prompt_change_comes_with_a_new_version() -> None:
    assert {prompt.version: prompt.fingerprint for prompt in prompts.ALL} == PINNED
