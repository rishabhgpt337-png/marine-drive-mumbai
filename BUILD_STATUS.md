# Build Status

## Native Unity Windows Build (Verified Current Primary Release)

- **Engine**: Unity `6000.3.5f2` (Unity 6.3 LTS), `Win64` (`StandaloneWindows64`, Mono2x, URP).
- **Executable**: [MarineDriveMumbai.exe](file:///C:/Users/Risha/Documents/Codex/2026-12-27/new-chat-3/outputs/MarineDriveMumbai/Builds/UnityWindows/MarineDriveMumbai.exe)
- **Launcher**: [Play.cmd](file:///C:/Users/Risha/Documents/Codex/2026-12-27/new-chat-3/outputs/MarineDriveMumbai/Play.cmd) launches `Builds\UnityWindows\MarineDriveMumbai.exe`.
- **Build Command**: `.\BuildUnity.ps1` (runs `Builder.Setup` and `Builder.Windows` sequentially in Unity batchmode and exits cleanly with exit code `0`; logs in `Builds/Logs/Unity-Setup.log` and `Builds/Logs/Unity-Windows.log`).
- **Build Configuration**:
  - `Builder.Windows()` builds `Assets/Scenes/MarineDrive.unity` with `BuildOptions.Development` so automated telemetry (`Unity.Profiling.ProfilerRecorder`, `FrameTimingManager`) and runtime console diagnostics remain verifiable.
  - Both `UnityEngine.Input` and the Unity Input System (`activeInputHandler = 2`) are enabled, with `Horizontal`, `Vertical`, `Mouse X`, `Mouse Y` axes configured in `InputManager.asset`.
  - Default startup quality is `Low` (`MarinePipelineLow.asset`, `1280x720` windowed, `30 FPS` cap), while `Medium` and `High` (`MarinePipelineMed.asset` with SSAO + Bloom + ACES + 2048 soft shadows + planar ocean reflections + realtime reflection probe) are registered in `ProjectSettings/QualitySettings.asset` so required shader variants are preserved in the build.

## Automated Verification (`-marineQA`)

Command executed after the final build with **0 Unity Editor processes open**:
```powershell
.\Builds\UnityWindows\MarineDriveMumbai.exe -marineQA -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile "...\work\player-qa.log"
```
- **Exit code**: `0` (`QA SHOTS COMPLETE`, `QA COMPLETE`, **0 errors / exceptions** in `player-qa.log`).
- **Outputs**:
  - 12 verification screenshots (`1280x720`) in `Screenshots/Unity/Player/` (`01 Promenade.png` .. `12 Hands.png`).
  - Road physics test report in [physics.txt](file:///C:/Users/Risha/Documents/Codex/2026-12-27/new-chat-3/outputs/MarineDriveMumbai/Screenshots/Unity/Player/physics.txt):
    - **Kestrel GT**: `0–100 km/h` in `4.50 s` (`100.14 km/h`, drift `0.012 m`, tilt `0.81 deg`, gear `3` @ `5655 rpm`); `100 -> 0 km/h` braking in `2.48 s` (`33.51 m`); reverse full lock `-3.75 km/h` (`4.51 m` arc radius); dry/wet emergency steering passed (`2.90 m` / `2.39 m`); 80 mm curb & barrier (`True`, `0.053 m` rise); reset (`0.008 m` offset, grounded `True`).
    - **Krait 1000**: `0–100 km/h` in `3.87 s` (`100.06 km/h`, drift `0.000 m`, tilt `2.00 deg`, gear `1` @ `12086 rpm`); `100 -> 0 km/h` braking in `2.88 s` (`37.07 m`); reverse foot-paddle `-3.42 km/h` (`6.73 m` arc radius); dry/wet emergency steering passed (`1.99 m` / `1.01 m`, `36.0 deg` / `23.4 deg` lean); 80 mm curb & barrier (`True`, `0.042 m` rise); reset (`0.000 m` offset, grounded `True`).
  - Performance report in [performance.txt](file:///C:/Users/Risha/Documents/Codex/2026-12-27/new-chat-3/outputs/MarineDriveMumbai/Screenshots/Unity/Player/performance.txt).

## Live Interactive Driving Verification (Without `-marineQA`)

Verified `Builds/UnityWindows/MarineDriveMumbai.exe` directly via real OS keyboard/mouse events (`1280x720` windowed, `manual_drive.ps1`):
- Startup sunset menu -> Garage (`Tab`) -> live driving of **Kestrel GT** (`W`/`D` steering, `[L]` lamps, `[V]` wipers, `[F3]` FPS HUD showing `30 FPS (Low)`, `71 km/h`, active digital dash and rear-view mirror).
- Live switch to **Krait 1000** (`Tab`) -> live riding (`W`/`A`, `69 km/h`–`76 km/h`, `30 FPS (Low)`).
- Coastal Map (`M`) -> Settings (`Esc` -> `Settings` -> `Medium` live toggle showing `17 FPS (Med)` with SSAO + ACES + Bloom + sunset lighting).
- **0 errors / 0 exceptions** in `work/manual-play.log`.
- Captures stored in `Screenshots/Unity/Manual/` (`01_StartupMenu.png` .. `06_MediumLive.png`).

## Legacy Fallback Note

The older Python/Panda3D release (`Builds/Windows/MarineDriveMumbai.exe`) and separate WebGL GitHub Pages edition remain untouched on disk for archival comparison only; `Play.cmd` now launches the native Unity Windows build.
