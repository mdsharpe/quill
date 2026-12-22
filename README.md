# quill

LLM-driven, single-player text adventure game. ASP.NET Core backend, plain HTML/JS
frontend, LLM integration via Microsoft.Extensions.AI (model-agnostic).

See [docs/architecture-decisions.md](docs/architecture-decisions.md) for the decisions
behind this structure — read it before changing anything architectural.

## Quickstart

No local .NET SDK required. Everything runs inside the .NET 10 SDK container via podman:

```bash
scripts/dotnet.sh build     # build the solution
scripts/dotnet.sh test      # run unit tests
```

(On SteamOS/Vibe AppImage sessions, podman needs `LD_LIBRARY_PATH` unset or crun fails;
the script handles this.)

## Environments

- **Local:** podman + `scripts/dotnet.sh` (above).
- **Codespaces / any devcontainer host:** open the repo — `.devcontainer/devcontainer.json`
  pins the same SDK image and runs `dotnet restore` post-create.

## Status

Scaffold only. Next up: slice 1 (walking skeleton — HTML page → `POST /api/turn` → LLM
narration). Full build plan in [docs/architecture-decisions.md](docs/architecture-decisions.md).
