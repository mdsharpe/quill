#!/usr/bin/env bash
# Build and run Quill in a container — no local .NET SDK required.
# Ctrl+C stops and removes the container.
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")"

IMAGE=quill
CONTAINER=quill
PORT="${PORT:-8080}"

usage() {
  cat <<EOF
Usage: ./run-container.sh [--no-build] [-h|--help]

Builds the image (cached when sources are unchanged) and runs Quill on
http://localhost:$PORT (default 8080). Ctrl+C stops and removes the container.

Options:
  --no-build   skip the build and run the existing image
  -h, --help   show this help

Environment:
  PORT         host port to publish (default: 8080)

If a .env file exists in the repo root it is passed through to the
container (e.g. a future LLM provider API key). It is gitignored.
EOF
}

if command -v podman >/dev/null 2>&1; then
  RUNTIME=podman
elif command -v docker >/dev/null 2>&1; then
  RUNTIME=docker
else
  echo "Error: neither podman nor docker was found on PATH." >&2
  exit 1
fi

case "${1:-}" in
  -h|--help)
    usage
    exit 0
    ;;
  --no-build)
    if ! "$RUNTIME" image inspect "$IMAGE" >/dev/null 2>&1; then
      echo "Error: no '$IMAGE' image exists yet — run ./run-container.sh once without --no-build." >&2
      exit 1
    fi
    ;;
  "")
    "$RUNTIME" build -t "$IMAGE" .
    ;;
  *)
    echo "Error: unknown option '$1' — try ./run-container.sh --help" >&2
    exit 1
    ;;
esac

if "$RUNTIME" ps --format '{{.Names}}' | grep -qx "$CONTAINER"; then
  echo "Error: a container named '$CONTAINER' is already running." >&2
  echo "Stop it first with: $RUNTIME stop $CONTAINER" >&2
  exit 1
fi
# Clear a stopped leftover with the same name, if any.
"$RUNTIME" rm -f "$CONTAINER" >/dev/null 2>&1 || true

ENV_ARGS=()
if [[ -f .env ]]; then
  ENV_ARGS=(--env-file .env)
fi

echo "Starting Quill on http://localhost:$PORT — Ctrl+C to stop."
exec "$RUNTIME" run --rm --name "$CONTAINER" -p "$PORT:8080" "${ENV_ARGS[@]}" "$IMAGE"
