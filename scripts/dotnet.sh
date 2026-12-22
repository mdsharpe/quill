#!/usr/bin/env bash
# Run dotnet commands inside the .NET 10 SDK container (podman).
# Usage: scripts/dotnet.sh build | test | run --project src/Quill.Api | ...
#
# Note: on this host (SteamOS + Vibe AppImage session), podman requires
# LD_LIBRARY_PATH to be unset or crun fails with a libstdc++ error.
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
IMAGE="mcr.microsoft.com/dotnet/sdk:10.0"

exec env -u LD_LIBRARY_PATH podman run --rm \
  -v "${REPO_ROOT}":/src:Z \
  -v quill-nuget:/root/.nuget/packages \
  -w /src \
  "${IMAGE}" dotnet "$@"
