"""Command line of the evaluation harness. Run it from the ``ai`` folder.

Check the datasets (no model needed):

    python -m evaluation validate

Measure the configured runtime (``LOCAL_LLM_*`` settings, the runtime must be local or private, for example the VDS
through an SSH tunnel) and write one JSON report per suite:

    python -m evaluation run extraction retrieval --output eval/reports
    python -m evaluation run all

Compare a candidate (another model, provider or prompt version) with a baseline; the exit code is 1 when a gated
metric regresses by more than the tolerance:

    python -m evaluation compare eval/reports/baseline.json eval/reports/candidate.json --tolerance 0.02
"""

from __future__ import annotations

import argparse
import asyncio
import sys
from collections.abc import Sequence
from pathlib import Path

from app.config import load_settings
from app.ollama_client import LocalModelUnavailable, OllamaClient
from evaluation.comparison import DEFAULT_TOLERANCE, compare, render
from evaluation.datasets import DEFAULT_EVAL_DIRECTORY, load_dataset
from evaluation.report import EvaluationReport
from evaluation.runner import run_suite
from evaluation.suites import SUITES

DEFAULT_REPORT_DIRECTORY = DEFAULT_EVAL_DIRECTORY / "reports"


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(
        prog="python -m evaluation", description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter
    )
    commands = parser.add_subparsers(dest="command", required=True)

    validate = commands.add_parser("validate", help="load and validate every dataset in the manifest")
    validate.add_argument("--eval-dir", type=Path, default=DEFAULT_EVAL_DIRECTORY)

    run = commands.add_parser("run", help="measure the configured runtime")
    run.add_argument("suites", nargs="+", choices=[*SUITES, "all"])
    run.add_argument("--eval-dir", type=Path, default=DEFAULT_EVAL_DIRECTORY)
    run.add_argument("--output", type=Path, default=DEFAULT_REPORT_DIRECTORY)

    comparison = commands.add_parser("compare", help="compare a candidate report with a baseline")
    comparison.add_argument("baseline", type=Path)
    comparison.add_argument("candidate", type=Path)
    comparison.add_argument("--tolerance", type=float, default=DEFAULT_TOLERANCE)
    return parser


def selected_suites(names: Sequence[str]) -> list[str]:
    return list(SUITES) if "all" in names else list(dict.fromkeys(names))


def validate(eval_dir: Path) -> int:
    for name, suite in SUITES.items():
        dataset = load_dataset(suite.dataset, suite.case_type, eval_dir)
        print(f"{name:<10} {dataset.name} v{dataset.version}: {len(dataset.cases)} cases")
    return 0


async def run(names: Sequence[str], eval_dir: Path, output: Path) -> int:
    settings = load_settings()
    # Load every dataset first so an invalid file fails before any slow model call.
    datasets = {
        name: load_dataset(SUITES[name].dataset, SUITES[name].case_type, eval_dir) for name in selected_suites(names)
    }
    client = OllamaClient(settings)
    try:
        for name, dataset in datasets.items():
            report = await run_suite(SUITES[name](client, settings), dataset, settings)
            path = report.write(output)
            print(f"{name}: {report.model} / {report.prompt_version} -> {path}")
            for metric in report.metrics:
                print(f"  {metric.name:<28}{'-' if metric.value is None else metric.value}")
    finally:
        await client.close()
    return 0


def compare_reports(baseline: Path, candidate: Path, tolerance: float) -> int:
    comparison = compare(EvaluationReport.read(baseline), EvaluationReport.read(candidate), tolerance)
    print(render(comparison))
    return 1 if comparison.regressions else 0


def main(arguments: Sequence[str] | None = None) -> int:
    options = build_parser().parse_args(arguments)
    try:
        if options.command == "validate":
            return validate(options.eval_dir)
        if options.command == "run":
            return asyncio.run(run(options.suites, options.eval_dir, options.output))
        return compare_reports(options.baseline, options.candidate, options.tolerance)
    # Invalid datasets, settings or reports and incomparable reports are all ValueErrors; unreadable files and an
    # unreachable runtime are reported the same way, without a traceback.
    except (ValueError, OSError, LocalModelUnavailable) as error:
        print(f"error: {getattr(error, 'detail', error)}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
