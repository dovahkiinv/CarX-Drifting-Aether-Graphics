# Aether Graphics

A graphics overhaul mod for CarX Drift Racing Online (`moddable` branch, Unity 2023.2.22f1). Part of the Aether mod series (named Aether up to 0.3.0).
Instead of using the game's renderer (HDRP), it renders the game using Aether Graphics' own DirectX 12 renderer. In the documents below, it may be referred to as Aether.

- **Graphics API is DirectX 12 only** (there is no DX11 or Vulkan backend or fallback).
- Uses a common code path across NVIDIA / AMD / Intel, with vendor-specific features enabled as runtime-detected options.
- Loaded as an Aether Mod by Aether Loader (a BepInEx 5 plugin, separate repository `CarX-Drifting-Aether-Loader`). Entry points for direct BepInEx loading and KSL are also included. It does not depend on kino. The in-game GUI is Dear ImGui, and AI agents integrate via MCP.
- Game logic, physics, scene management, and input remain untouched. Aether handles rendering, profiling, and diagnostics.

## Features

| Area | Details |
|---|---|
| Renderer | Runs as a Unity render pipeline (HDRP is never created). Clustered forward, cascaded shadows, render graph |
| Sky & Light | Physically based atmosphere, time-of-day sun and moon, stars, volumetric clouds and cloud shadows, synced with game day/night |
| Materials | Car paint (clear coat, flakes, chrome), wheels, lamps, low-beam headlights |
| Reflections | Screen-space reflections (SSR), software BVH ray-traced reflections (no DXR required), reflection probes |
| Indirect Light | Radiance Cascades (ray-traced), screen-space bounce light, ambient occlusion |
| Free Camera | Toggle with F11 (hides UI; move, look around, change FOV). Uses path tracing while active |
| Effects | Volumetric fog, tire smoke (custom simulation model), bloom, lens flare, motion blur, TAA, auto-exposure, tonemapping |
| Profiling & Diagnostics | VRAM breakdown, GPU timestamps, benchmark, frame capture, overlay (F10), MCP server |

See [docs/architecture/rendering-features.md](docs/architecture/rendering-features.md) for how each feature works and its settings.

Settings are located in the F10 overlay. The game's own graphics settings are not read.

## Structure

```
src/AetherGraphics.Managed/   C# mod (net472)
  Loaders/            Entry points for Aether Loader / BepInEx / KSL
  Pipeline/           Unity render pipeline (AetherPipeline)
  SceneCapture/       Scene capture (meshes, materials, lights, particles, tire smoke)
  GameIntegration/    Game-specific handling (DX12 workarounds, quality settings, day/night)
  Diagnostics/        Development helpers
src/AetherGraphics.Native/    Native runtime (C++20, D3D12). AetherGraphicsNative.dll and test host AetherHost.exe
  Device/             Unity boundary (UnityBridge), host abstraction (Host.h), GPU info
  Renderer/           Frame, scene renderer, render graph, BVH, smoke physics, GPU timestamps
  Scene/              Scene data store
  Resources/          GPU resource management (source for VRAM breakdown)
  Profiler/           Frame statistics, benchmark
  Shaders/            Runtime HLSL compilation and error tracking
  ImGui/              Overlay
  Ipc/                Named pipe and API
  Core/               Settings, logging, common utilities
src/AetherGraphics.MCP/       MCP server (C#, net10, stdio <-> named pipe)
shaders/              HLSL shaders
unity/                Editor script to build the HDRP DX12 compute shader bundle (for reference hdrp mode)
scripts/              Build, deploy, launch, and test scripts
tests/host/           Test host (runs the runtime without the game)
third_party/          Dear ImGui, nlohmann/json, XeGTAO
docs/                 Design and procedures
```

## Usage (Development Environment)

See [docs/development/build.md](docs/development/build.md) for detailed instructions.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-native.ps1     # AetherGraphicsNative.dll, AetherHost.exe
dotnet build src\AetherGraphics.MCP\AetherGraphics.MCP.csproj -c Release                         # MCP server
dotnet build src\AetherGraphics.Managed\AetherGraphics.Managed.csproj -c Release -p:Loader=BepInEx "-p:GameDir=<game folder>"   # C# mod
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\deploy.ps1           # Deploy to game (close game first)
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\launch-game.ps1      # Launch via Steam with -force-d3d12
```

- Launch the game with **`-force-d3d12`** (via Steam launch options or `scripts\launch-game.ps1`). If launched on DX11, Aether does nothing and logs that fact.
- **F10** toggles the overlay.
- **F11** toggles free camera (hides UI; WASD to move, mouse to look, wheel for FOV; uses path tracing while active).
- Logs, captures, and benchmark results are stored in `<Game>\AetherLoader\mods\AetherGraphics\` (`logs\aether.jsonl`, `captures\`, `benchmarks\`), and settings in `<Game>\AetherLoader\config\nec093.aether.graphics\aether.json`.

## AI Integration (MCP)

`build\mcp\Release\AetherGraphics.MCP.exe` is the MCP server. See [docs/diagnostics/mcp-api.md](docs/diagnostics/mcp-api.md) for the list of tools and schemas.

```json
{ "mcpServers": { "aether-graphics": { "command": "C:\\path\\to\\build\\mcp\\Release\\AetherGraphics.MCP.exe", "args": [] } } }
```

- Read-only by default. Control tools (changing settings, captures, benchmarks, etc.) are only exposed when `--allow-control` is passed, and also obey the in-game `mcpControl` setting (`deny` / `ask` / `allow`, default `ask`). With `ask`, an approval dialog appears in-game.
- Communication uses a named pipe (`\\.\pipe\AetherGraphics.Runtime`) accessible only to the same Windows user on this PC. The AI cannot touch the GPU device or resource lifetimes.

## Documentation

| Document | Contents |
|---|---|
| [docs/development/build.md](docs/development/build.md) | Requirements, building, deploying, testing, dev helpers |
| [docs/architecture/overview.md](docs/architecture/overview.md) | Overall architecture, threads, frame flow |
| [docs/architecture/dx12-integration.md](docs/architecture/dx12-integration.md) | Unity D3D12 device integration method and invariants |
| [docs/architecture/hdrp-independence.md](docs/architecture/hdrp-independence.md) | Replacing the game's render pipeline, render modes |
| [docs/architecture/renderer.md](docs/architecture/renderer.md) | Renderer skeleton (render graph, passes, bindings, lighting) |
| [docs/architecture/rendering-features.md](docs/architecture/rendering-features.md) | Rendering features (sky, clouds, materials, reflections, indirect light, smoke, post-processing) and settings |
| [docs/architecture/scene-capture.md](docs/architecture/scene-capture.md) | Scene capture |
| [docs/architecture/scene-data-contract.md](docs/architecture/scene-data-contract.md) | Scene data contract between C# and native |
| [docs/architecture/material-translation.md](docs/architecture/material-translation.md) | Game material translation |
| [docs/architecture/gpu-resources.md](docs/architecture/gpu-resources.md) | GPU resource management and VRAM breakdown |
| [docs/diagnostics/mcp-api.md](docs/diagnostics/mcp-api.md) | MCP tools reference |
| [docs/diagnostics/troubleshooting.md](docs/diagnostics/troubleshooting.md) | Troubleshooting |
| [docs/design/custom-maps.md](docs/design/custom-maps.md) | Custom maps and world representation design (planned: huge maps, vegetation, light, seasons/wind/weather, collisions, particles) |
| [AGENT.md](AGENT.md) | Instructions for agents working in this repository |

## Third-Party Software

Dear ImGui (MIT), nlohmann/json (MIT), and Intel XeGTAO (MIT) are bundled in `third_party/`. Unity Native Plugin API headers (Unity Companion License) are not included in the repository and are referenced from the Unity Editor installation.
Aether Graphics is an unofficial mod and is not created, endorsed, or supported by CarX Technologies or Unity Technologies.
