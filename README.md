# quill

LLM-driven, single-player text adventure game. ASP.NET Core backend, plain HTML/JS
frontend, LLM integration via Microsoft.Extensions.AI (model-agnostic).

See [docs/architecture-decisions.md](docs/architecture-decisions.md) for the decisions
behind this structure — read it before changing anything architectural.

## Quickstart

The SDK is pinned to .NET 11.0.101 in `global.json`. Bootstrap it, then build and test:

```bash
./scripts/bootstrap-dotnet.sh
export PATH="$HOME/.local/bin:$PATH"
dotnet restore
dotnet build     # build the solution
dotnet test      # run unit tests
```

## Environments

- **Cloud sessions:** the agent installs missing runtimes at session time. Follow
  `AGENTS.md` and run the bootstrap script before using .NET commands.

## Status

Scaffold complete and shipped. The slice plan is **proposed, not greenlit** —
the owner reviews and discusses before implementation; do not start coding
without an explicit go-ahead. Provider chosen: Anthropic (Claude). Current
status, decisions and open questions:
[docs/architecture-decisions.md](docs/architecture-decisions.md).
