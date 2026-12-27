# Resume Development

Start in this directory: `C:\Users\Risha\Documents\Codex\2026-12-27\new-chat-3\outputs\MarineDriveMumbai`.

## Current Verified Checkpoint (Native Unity Windows Build)

- **Playable Native Unity EXE**: [MarineDriveMumbai.exe](file:///C:/Users/Risha/Documents/Codex/2026-12-27/new-chat-3/outputs/MarineDriveMumbai/Builds/UnityWindows/MarineDriveMumbai.exe) (built via Unity `6000.3.5f2`, URP, Win64) and launched via [Play.cmd](file:///C:/Users/Risha/Documents/Codex/2026-12-27/new-chat-3/outputs/MarineDriveMumbai/Play.cmd).
- **Important Laptop Safety Rule**: On this `Ryzen 5 7520U` / `512 MB` UMA Radeon laptop, never open two Unity Editors simultaneously, never run `Medium`/`High` Play Mode inside the open Editor GUI, and always close the Editor before launching `Builds/UnityWindows/MarineDriveMumbai.exe`.
- **Rebuilding from CLI**: Run `.\BuildUnity.ps1` in PowerShell (executes batchmode `Builder.Setup` and `Builder.Windows` sequentially and exits cleanly; build logs saved to `Builds/Logs/`).
- **Running Automated QA (`-marineQA`)**:
  ```powershell
  .\Builds\UnityWindows\MarineDriveMumbai.exe -marineQA -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile "..\..\work\player-qa.log"
  ```
  Outputs 12 screenshots, `physics.txt`, and `performance.txt` to `Screenshots/Unity/Player/`.
- **Backup Checkpoint**: Pre-session uncommitted assets and scripts were backed up at `..\..\backups\checkpoint_20261227_2131`.

## Key Documentation

- [BUILD_STATUS.md](file:///C:/Users/Risha/Documents/Codex/2026-12-27/new-chat-3/outputs/MarineDriveMumbai/BUILD_STATUS.md) — Verified build, `-marineQA`, and live interactive test evidence.
- [PERFORMANCE_REPORT.md](file:///C:/Users/Risha/Documents/Codex/2026-12-27/new-chat-3/outputs/MarineDriveMumbai/PERFORMANCE_REPORT.md) — Measured `720p Low` FPS, frame times, memory, draw calls, and `Medium` comparison.
- [RENDERING_AUDIT.md](file:///C:/Users/Risha/Documents/Codex/2026-12-27/new-chat-3/outputs/MarineDriveMumbai/RENDERING_AUDIT.md) — Mapping of URP shaders, PBR assets, SSAO/Bloom/ACES, ocean physics/reflections, and culling/LOD optimizations.
- [KNOWN_ISSUES.md](file:///C:/Users/Risha/Documents/Codex/2026-12-27/new-chat-3/outputs/MarineDriveMumbai/KNOWN_ISSUES.md) — Remaining hardware/visual limitations and next polish items.
