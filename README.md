# quill

LLM-driven, single-player text adventure game. ASP.NET Core backend, plain HTML/JS
frontend, LLM integration via Microsoft.Extensions.AI (model-agnostic).

See [docs/architecture-decisions.md](docs/architecture-decisions.md) for the decisions
behind this structure — read it before changing anything architectural.

## Quickstart

```bash
dotnet restore
dotnet build     # build the solution
dotnet test      # run unit tests
```

## Environments

- **Cloud sessions:** the .NET SDK and dependencies are set up in the session —
  run the commands above directly.

## Status

Scaffold only. Next up: slice 1 (walking skeleton — HTML page → `POST /api/turn` → LLM
narration). Full build plan in [docs/architecture-decisions.md](docs/architecture-decisions.md).
