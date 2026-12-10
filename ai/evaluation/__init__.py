"""Offline quality evaluation of the local AI service.

Runs the service's own code paths (prompts, quote grounding, embedding input formats) against small, synthetic,
hand-labelled datasets in ``eval/`` and writes versioned JSON reports that can be compared across models and prompt
versions. It is a development and release tool: it is not installed into the service image and never reads real
contracts.
"""
