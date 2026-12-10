#!/usr/bin/env bash
# Runs the AI quality evaluation (ai/evaluation) against the production models and keeps the reports on this server
# (/opt/termorai/eval-reports); they are never copied into the repository. Installed as termorai-evaluate.
#
#   sudo termorai-evaluate validate              check the datasets, no model call
#   sudo termorai-evaluate run all               every suite (tens of minutes on CPU); or: run extraction retrieval ...
#   sudo termorai-evaluate list                  reports, newest first
#   sudo termorai-evaluate compare OLD.json NEW.json [--tolerance 0.02]
#
# It runs the evaluation code of the deployed build in a throwaway container of the deployed AI image, on the
# stack's internal network, so Ollama stays unpublished. Generations share the CPU with live AI tasks: run it
# when the site is quiet. Run as root.
set -euo pipefail

APP_DIR=/opt/termorai
ENV_FILE="$APP_DIR/.env"
REPORTS="$APP_DIR/eval-reports"
AI_UID=10001 # the unprivileged user of the AI image

[[ $EUID -eq 0 ]] || { echo "run as root (sudo termorai-evaluate ...)" >&2; exit 1; }

setting() { grep "^$1=" "$ENV_FILE" | cut -d= -f2- || true; }

tag="$(setting API_TAG)"
src="$APP_DIR/build/api-$tag/ai"
[[ -n "$tag" && -d "$src/evaluation" ]] \
  || { echo "the sources of the deployed build ($tag) are missing; run deploy.sh api first" >&2; exit 1; }
install -d -m 750 -o "$AI_UID" -g "$AI_UID" "$REPORTS"

command="${1:-}"
[[ $# -gt 0 ]] && shift
case "$command" in
  list)
    ls -1t "$REPORTS"
    exit 0
    ;;
  validate) arguments=(validate) ;;
  run)
    [[ $# -gt 0 ]] || set -- all
    arguments=(run "$@" --output /reports)
    ;;
  compare)
    [[ $# -ge 2 ]] || { echo "usage: termorai-evaluate compare OLD.json NEW.json [--tolerance N]" >&2; exit 2; }
    old="$(basename "$1")" new="$(basename "$2")"
    shift 2
    arguments=(compare "/reports/$old" "/reports/$new" "$@")
    ;;
  *)
    sed -n '5,8p' "$0" >&2
    exit 2
    ;;
esac

model="$(setting LOCAL_LLM_MODEL)"
embedding_model="$(setting LOCAL_EMBEDDING_MODEL)"
threads="$(setting LOCAL_LLM_NUM_THREAD)"

exec docker run --rm \
  --network termorai_default \
  --user "$AI_UID:$AI_UID" \
  --memory 512m \
  -e LOCAL_LLM_BASE_URL=http://ollama:11434 \
  -e LOCAL_LLM_MODEL="${model:-qwen3:4b-instruct-2507-q4_K_M}" \
  -e LOCAL_EMBEDDING_MODEL="${embedding_model:-qwen3-embedding:0.6b}" \
  -e LOCAL_LLM_NUM_THREAD="${threads:-4}" \
  -v "$src:/work:ro" \
  -v "$REPORTS:/reports" \
  -w /work \
  "termorai-ai:$tag" \
  python -m evaluation "${arguments[@]}"
