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
- Development must be **session-agnostic**: the repo is the durable artifact; any session on any machine picks up from repo state.
- **Pacing:** the owner reviews and discusses before implementation. Do not start coding slices without an explicit go-ahead.

## Current status (2026-12-23)

- **All 7 slices complete and shipped to `main`.** The game is playable end-to-end.
- Workflow pivoted to **direct-to-main** (owner decision, 2026-12-23): no PRs, no feature branches. Commits go straight to `main`.
- Development environment: **cloud sessions**; the local Deck host has no host build path (see Environment below).
- .NET 11 aligned: SDK `11.0.101` pinned in `global.json`, all projects target `net11.0`.
- LLM provider: **Anthropic (Claude)** chosen (decision 10), but currently running on `StubChatClient` — a deterministic echo client that simulates tool-call proposals. Real provider wiring = swap `IChatClient` registration in `Program.cs`.
- 11 unit tests passing, 0 build warnings.

## Environment

- Repo: `git@github.com:mdsharpe/quill.git`, local clone `/home/deck/src/quill`.
- Future cloud agents run `./scripts/bootstrap-dotnet.sh` before .NET commands; it installs the SDK pinned in `global.json` when missing.
- The local Deck host (SteamOS) has no .NET SDK — local sessions should not attempt host builds; use a cloud session, or the container path below.
- Container path (added 2026-12-24, owner greenlit): a multi-stage `Dockerfile` at the repo root builds and runs the app under any OCI runtime (podman or docker) with no host SDK — `./run-container.sh` wraps build + run (`podman build -t quill .` then `podman run --rm -p 8080:8080 quill`). The build-stage SDK image is pinned to the `global.json` version; details in README "Run in a container".
- Background processes started with `nohup ... &` in bash do **not** survive between bash calls in this environment; use the runtime's managed process tools for long-running commands.
- The .NET 11 SDK creates `Quill.slnx` (new XML solution format), not `.sln`.
- `Directory.Build.props` disables SourceLink git queries (`EnableSourceControlManagerQueries=false`): they fail on bind-mounted repos, and Quill never publishes NuGet packages.
- SSH auth to GitHub works from the host (key `~/.ssh/id_ecdsa`); agent can commit and push directly. Commit identity on the Deck is repo-local: Matt Sharpe <3875370+mdsharpe@users.noreply.github.com>.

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

### 10. LLM provider — Anthropic (Claude) for v1
Chosen by the owner (2026-12-22) for slice 1: Claude via the Anthropic adapter for Microsoft.Extensions.AI. Swappable later per decision 2 (DI registration only). Specific model TBD. API key handling: see Open questions.

### 11. SDK and target framework — .NET 11
The SDK is pinned to `11.0.101` in `global.json`. All projects target `net11.0`, and `Microsoft.AspNetCore.OpenApi` is aligned to `11.0.1`. Future cloud agents run `scripts/bootstrap-dotnet.sh` at session start to install missing ICU dependencies and the pinned SDK.

### Directive: vertical slices
Implement feature-by-feature end-to-end; no layer-by-layer buildout. Riskiest integration (LLM round-trip) goes in slice 1. Every slice ends with a playable game.

## Descoped for v1
- Multi-user / shared world state / presence
- Up-front world generation (lazy generation as the player explores)
- D&D rules-engine complexity

## Build plan — vertical slices (ALL COMPLETE)
1. **Walking skeleton** ✅ — HTML page → `POST /api/turn` → LLM narration; no game state.
2. **Look** ✅ — hardcoded room; deterministic description + LLM narration. Domain entities + repos.
3. **Movement** ✅ — exits between rooms; `MoveTo` tool; invalid exits rejected deterministically. Tool-calling infrastructure.
4. **Inventory** ✅ — items in rooms; `TakeItem`/`DropItem` tools; status panel with game state.
5. **Combat** ✅ — `Attack` tool, HP, death. Damage math deterministic (player deals 3, enemies counterattack).
6. **Lazy world generation** ✅ — unmapped exits trigger LLM room generation via `generate_room` tool; reverse exits auto-created.
7. **Polish** ✅ — logging, input validation, structured error responses, health check, prompt tidy-up.

Per slice: mocked-`IChatClient` unit tests in the inner loop; manual live-model check only on request.

## Open questions
- Which Claude model to use when wiring the real provider — owner to pick.
- API key plumbing: environment variable or gitignored `.env`, never committed (`.gitignore` covers `*.env`). Ephemeral cloud sessions may not persist dotnet user-secrets — confirm the mechanism when wiring the real provider.
- Real provider wiring: swap `StubChatClient` for the Anthropic `IChatClient` adapter in `Program.cs`. The Microsoft.Extensions.AI.Anthropic package name needs to be confirmed (the obvious name doesn't exist on NuGet).
