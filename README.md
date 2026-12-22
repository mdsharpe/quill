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

Scaffold complete and shipped. The slice plan is **proposed, not greenlit** —
the owner reviews and discusses before implementation; do not start coding
without an explicit go-ahead. Provider chosen: Anthropic (Claude). Current
status, decisions and open questions:
[docs/architecture-decisions.md](docs/architecture-decisions.md).
