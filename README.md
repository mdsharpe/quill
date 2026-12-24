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
python3 scripts/restore-dotnet.py
dotnet build --no-restore
dotnet test --no-build
```

`restore-dotnet.py` tries a normal restore first. Only for the known NuGet `NU1301`
proxy CONNECT 403 does it retry through a short-lived, loopback-only relay restricted
to NuGet hosts. The relay uses the existing proxy credentials in memory and never
writes them to disk.

## Run in a container

The multi-stage `Dockerfile` at the repo root builds and runs the app with no local
.NET SDK — only a container runtime is needed. The helper script wraps the whole
flow (build, then run; Ctrl+C stops and removes the container):

```bash
./run-container.sh              # build (cached if unchanged), then run
./run-container.sh --no-build   # skip the build, run the existing image
PORT=9000 ./run-container.sh    # publish on a different host port
```

Open <http://localhost:8080> to play — the app currently runs on the stub chat
client, so no API key is needed. Health check: <http://localhost:8080/health>.

The equivalent raw commands (examples use `podman`; `docker` works the same):

```bash
podman build -t quill .
podman run --rm -p 8080:8080 quill
```

- The build-stage image is pinned to `sdk:11.0.101`, the exact SDK in `global.json`
  (`rollForward` is disabled there) — bump the image tag together with `global.json`.
- The runtime stage floats on `aspnet:11.0` so runtime patches are picked up on
  rebuild, and runs as the non-root `app` user from the base image.
- Tests run in CI, not in the image build.
- When the real LLM provider is wired up, put the key in a gitignored `.env` at the
  repo root — the script passes it through automatically (`--env-file`), or use
  `podman run --rm -p 8080:8080 --env-file .env quill` directly.

## Environments

- **Cloud sessions:** the agent installs missing runtimes at session time. Follow
  `AGENTS.md` and run the bootstrap script before using .NET commands.
- **Container:** see [Run in a container](#run-in-a-container) — builds and runs
  with no host .NET SDK.

## Status

All 7 vertical slices are complete and shipped to `main` — the game is playable
end-to-end. LLM provider: Anthropic (Claude) chosen, currently running on the
stub chat client (real provider wiring is an open question). Workflow is
direct-to-main. Full status, decisions and open questions:
[docs/architecture-decisions.md](docs/architecture-decisions.md).
