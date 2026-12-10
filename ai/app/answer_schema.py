"""The JSON schema a model answer is constrained to."""

from __future__ import annotations

from typing import Any

from pydantic import BaseModel


def answer_schema(model_type: type[BaseModel]) -> dict[str, Any]:
    """The JSON schema of ``model_type`` with every property of every object required.

    Constrained decoding lets the model leave out any property that is not required, and a small model readily
    does, silently dropping fields the prompt asks for (preferred skills, education, improvements). Requiring them
    all makes the model answer each one; a value it cannot fill is still null or an empty list, so validation and
    the defaults of the Pydantic model are unchanged.
    """
    schema = model_type.model_json_schema(by_alias=True)
    for node in (schema, *schema.get("$defs", {}).values()):
        properties = node.get("properties")
        if properties:
            node["required"] = list(properties)
    return schema
