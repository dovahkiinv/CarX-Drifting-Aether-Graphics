# Handoff Notes (`E:\AETHER_GPU`)

Base repository: `nec093/CarX-Drifting-Aether-Graphics` (`main`), configured for **CarX Drift Racing Online** (`moddable` branch, DX12 `-force-d3d12`) with **KSL v1.0.14** + **Kino Mod** (`0Harmony` + signed `.ksm`).

## Changes Applied (see `git diff` and `git status`)

1. **DX12 Livery Baking Fix**
   - `src/AetherGraphics.Managed/GameIntegration/LiveryDx12Fix.cs` (new)
   - `src/AetherGraphics.Managed/Loaders/Ksl/AetherKslMod.cs` (`LiveryDx12Fix.Apply()` in `Start()`)
   - `src/AetherGraphics.Managed/Loaders/BepInEx/AetherPlugin.cs` (`LiveryDx12Fix.Apply()` in `Awake()`)
   - `src/AetherGraphics.Managed/AetherGraphics.Managed.csproj` (references `0Harmony.dll` from `lib/` for `Ksl` and `BepInEx\core` for `BepInEx`)
   - **Why:** `LiveryDilate.compute` ships without DX12 kernels (`Kernel index (0/1/2) out of range`), leaving `VinylSystem.VinylWorker` livery textures empty `(0,0,0,0)`. Harmony prefixes replace `ClearTarget`, `DilateDiffuse`, and `DilateMaterial` with `CommandBuffer.ClearRenderTarget` / `CommandBuffer.Blit`. `DilateMaterialPrefix` clears `_MaterialProperties` to `0` so `hdrp` mode does not display rainbow `_Spectrum` iridescence across the body/windshield.
   - `src/AetherGraphics.Managed/SceneCapture/SceneCapture.cs` (line 374): also re-checks unnamed runtime `Texture2D` updates.

2. **WorldSpace Canvases / Custom Dash Indicators (`kino_indicators/Canvas_Root`)**
   - `src/AetherGraphics.Managed/Pipeline/AetherPipeline.cs`
   - Added `EnsureWorldCanvasesOnUiLayer()` / `SetUiLayer()` so active `WorldSpace` canvases (e.g., AEM CD5 digital dash RPM bar, gear, speed, tire pressures) are moved onto `kUiLayer` (`5`) and rendered by `DrawRenderers` on the main camera. Also added `ForwardOnly`, `Forward`, and `Always` shader pass names for offscreen cameras.

3. **Custom Mod & Map Shaders / Emissions / Masks / Foliage**
   - `src/AetherGraphics.Managed/SceneCapture/MaterialTranslator.cs`
     - Skips `Hidden/InternalErrorShader` (`ClassSkip`) to hide broken billboard quads on custom maps.
     - Detects `_ALPHATEST_ON` / renderQueue `2450..2999` and `_DOUBLESIDED_ON` keywords in addition to `_AlphaCutoffEnable` / `_DoubleSidedEnable`.
     - Added support for `Shader Graphs/CarInterior 2` (`_EmissionMap`, `_EmissionPower`, `_EmissionColor`, `_MaskMap`), `Shader Graphs/Bitten's CarLights Shader V1.0` (`_ERunningMask` / `_EmissionMask`, `_EmissionIntensity`), and `Shader Graphs/mozRefraction_Shader_V1_4_CarGlass` (`_TintTexture` -> `ClassVehicleGlass`).
     - Added `ClassTransparent` translation for transparent HDRP shader graphs (`_BaseColorMap` + `transparent`), `_FaceColor`/`_BaseColor`/`_Color` tinting on `ClassUnlit`, and fallback support for custom shaders with/without base textures (e.g., `Shader Graphs/Carbon Fiber` with `_Normal_map`).
     - Treats alpha-tested double-sided `HDRP/Lit` cards as `ClassVegetation`.
   - `shaders/scene_forward.hlsl`
     - Added two-sided foliage light transmission for `CLASS_VEGETATION` so crossed-quad trees do not render one half pitch black.

4. **Default Settings & Build Scripts**
   - `src/AetherGraphics.Native/Core/Config.h`
     - `testTriangle = false`
     - `naturalTiling = false` (prevents hex-tiling from distorting UVs on static-batched custom map props/banners/barriers)
     - `smokeOpacity = 0.05f`
   - `scripts/build-hdrp-bundle.ps1`
     - Fixed `-executeMethod` namespace typo (`Aether.Editor` -> `AetherGraphics.Editor`).

## Local Build Environment Notes

- **Game Dir:** `D:\SteamLibrary\steamapps\common\CarX Drift Racing Online`
- **C++ Native Build:** VS 2022 BuildTools (`Visual Studio 17 2022`), Windows SDK `10.0.26100.0`, Unity PluginAPI at `C:\Program Files\Unity\Hub\Editor\6000.3.19f1\Editor\Data\PluginAPI`.
- **HDRP DX12 Bundle:** Unity `C:\Program Files\Unity 2023.2.20f1\Editor\Unity.exe`.
- **KSL SDK & Signing:** `lib\KSL.API.dll`, `lib\0Harmony.dll`, `tools\maykr.exe`, dev key at `D:\SteamLibrary\steamapps\common\CarX Drift Racing Online\kino\dev\AetherGraphics_maykr.kmc`.
- **Note on `build/`:** Excluded from `E:\AETHER_GPU` to keep the directory small (~11 MB). Run `scripts\fetch-deps.ps1`, `cmake -S src\AetherGraphics.Native -B build\native -G "Visual Studio 17 2022" -A x64 ...`, `dotnet build ... -p:Loader=Ksl`, and `tools\maykr.exe` before `scripts\deploy.ps1 -Loader Ksl`.

## Known Open Items for Further Work
- **Garage yellow banner flickering / z-fighting:** Thin prop meshes in the garage still show triangle z-fighting in Aether's native renderer.
- **`hdrp` fallback mode windshield shadow artifact:** Under `-force-d3d12` with CarX's `GpuCullingPass` disabled, `renderMode = "hdrp"` shows a blocky dark shadow on `CarGlass` (does not occur in `renderMode = "aether"`).
- **Livery preview thumbnails (`IconGenerator`):** Live-rendered car/livery preview thumbnails using HDRP shaders appear magenta under `AetherPipeline`.
