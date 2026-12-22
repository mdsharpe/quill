# Quill — Architecture Decisions

LLM-driven, single-player text adventure game. ASP.NET backend, plain HTML/JS frontend.
Primary goal: learn server-side LLM integration (model-agnostic). Fun is secondary.

This document is the durable record of decisions greenlit by the project owner.
Future sessions: read this before changing anything architectural.

## Owner context

- Production app at work: modular monolith, evolved from Clean Architecture, separated by domain as it grew.
- Priority: **architecture realism > test coverage**.
- Tests are welcome when they help the coding process (fast dev feedback loop). No heavyweight e2e in the dev inner loop.
- **Build vertical slices, not horizontal** — feature-by-feature end-to-end through all layers.
- Development must be **session-agnostic**: the repo is the durable artifact; any session on any machine picks up from repo state. Environments are reproducible via the committed devcontainer.

## Environment

- Repo: `git@github.com:mdsharpe/quill.git`, local clone `/home/deck/src/quill` (SteamOS Holo, host `matt-laptop`).
- No .NET SDK on the host — by design. All .NET commands run inside the `mcr.microsoft.com/dotnet/sdk:10.0` container via podman. See `scripts/dotnet.sh`.
- On this host, podman commands must be prefixed with `env -u LD_LIBRARY_PATH` (the Vibe AppImage's bundled libstdc++ breaks crun otherwise). `scripts/dotnet.sh` handles this.
- Background processes started with `nohup ... &` in bash do **not** survive between bash calls in this environment; use the runtime's managed process tools for long-running commands.
- The .NET 10 SDK creates `Quill.slnx` (new XML solution format), not `.sln`.
- `Directory.Build.props` disables SourceLink git queries (`EnableSourceControlManagerQueries=false`): they fail on bind-mounted repos, and Quill never publishes NuGet packages.
- SSH auth to GitHub works from the host (key `~/.ssh/id_ecdsa`); agent can commit and push directly.

## Greenlit decisions

### 1. LLM client — Microsoft.Extensions.AI
Microsoft's official abstraction layer for LLMs in .NET. Core interface `IChatClient`; DI-friendly, built for ASP.NET Core. Chosen as the production-realistic option over hand-rolled HTTP or provider-specific SDKs.

### 2. Model-agnosticism — via `IChatClient`
No custom abstraction. Swapping providers = changing DI registration, not code. First-party adapters: OpenAI, Azure AI; community: Anthropic, Ollama, Gemini.

### 3. Tool-calling — provider-native, mediated by M.E.AI
C# methods annotated as tools; framework handles schema generation and the tool-call round-trip. Invariant: **the LLM proposes actions; the backend validates and applies them deterministically.** The LLM never writes game state directly.

### 4. Game engine shape — in-memory + repository interface
Singleton game service holds world state in C# objects; state resets on restart (fine for v1 single-player). All state access via repository interfaces (`IRoomRepository`, `IPlayerRepository`, …) so EF Core/SQLite can be swapped in later without touching game logic or LLM tools.

### 5. API surface — REST for v1
Frontend POSTs player input to `/api/turn`, receives updated state + LLM narration. SignalR deferred (additive later if multi-user returns). Known limitation: the world cannot speak unprompted — a v2 problem.

### 6. Auth & users — none for v1
Single anonymous player, single shared world, hardcoded "current player". No login, no user table. Repository interfaces are where per-user partitioning would slot in later.

### 7. Frontend — plain HTML/JS for v1
Static page served by ASP.NET: text input, scrolling game log, status panel (HP/inventory/location). Blazor explicitly rejected. Vue considered and deferred (no benefit at this UI complexity; REST decoupling allows later migration).

### 8. Testing — lightweight unit tests as dev feedback loop
Fast unit tests with a mocked `IChatClient` in the `dotnet test` inner loop; verifies the deterministic half (HP math, validation, inventory rules). Recorded fixtures and live-model evals are optional, manual, on-demand only — never in the inner loop. Live evals noted as the interesting work-relevant skill (prompt-drift detection) for later.

### 9. Solution structure — 4 projects + tests
```
Quill.slnx
├── src/
│   ├── Quill.Domain/          # Entities (Room, Player, Item), game rules, repository interfaces. Zero dependencies.
│   ├── Quill.Application/     # Use cases, LLM tool definitions, prompt building.
│   ├── Quill.Infrastructure/  # M.E.AI client + provider adapter, in-memory repos, LLM orchestration.
│   └── Quill.Api/             # ASP.NET: REST controllers, static HTML/JS, DI composition root.
└── tests/
    └── Quill.Application.Tests/   # Fast unit tests, mocked IChatClient.
```
Layering (dependency direction) is compile-time-enforced; domain modules split out later only when the game grows, mirroring the owner's work app. Vertical slices (delivery order) cut across these layers.

### Directive: vertical slices
Implement feature-by-feature end-to-end; no layer-by-layer buildout. Riskiest integration (LLM round-trip) goes in slice 1. Every slice ends with a playable game.

## Descoped for v1
- Multi-user / shared world state / presence
- Up-front world generation (lazy generation as the player explores)
- D&D rules-engine complexity

## Build plan — vertical slices (proposed, pending final greenlight)
1. **Walking skeleton** — HTML page → `POST /api/turn` → LLM narration; no game state. Proves the M.E.AI round-trip end-to-end.
2. **Look** — one hardcoded room; deterministic description + LLM narration. Domain entities + repos appear.
3. **Movement** — exits between rooms; `MoveTo` tool; invalid exits rejected deterministically.
4. **Inventory** — items in rooms; `TakeItem`/`DropItem` tools; status panel.
5. **Combat** — `ApplyDamage` tool, HP, death. Damage math is ours, not the model's.
6. **Lazy world generation** — exploring into an unmapped exit makes the LLM generate the new room (via tool).
7. **Polish** — logging, error handling, prompt tidy-up.

Per slice: mocked-`IChatClient` unit tests in the inner loop; manual live-model check only on request, typically at slice boundaries.

## Open questions
- Which LLM provider/API key to use first (Anthropic, OpenAI, or local via Ollama) — needed for slice 1.
- Provider choice is a DI registration + user-secrets concern; keep keys out of the repo (`.gitignore` already covers `*.env`; use dotnet user-secrets).
