# Performance Report

## Test Environment

- **Machine**: HP Laptop, `AMD Ryzen 5 7520U`, integrated `AMD Radeon(TM) Graphics` (`512 MB` AdapterRAM / `7805 MB` D3D12 shared graphics memory, driver `32.0.21042.1001`), `15.24 GB` system RAM (`6.71 GB` free before standalone launch), Windows 11.
- **Executable**: `Builds/UnityWindows/MarineDriveMumbai.exe` (Unity `6000.3.5f2`, Direct3D 12 feature level `12.2`, **0 Unity Editors running**).
- **Resolution & Preset**: `1280x720` windowed, `Low` preset (`MarinePipelineLow.asset`, `renderScale = 0.85`, MSAA off, hard 1024 shadow map `48 m`, 1 cascade, SSAO/HDR/Bloom/Planar/Probe disabled), `30 FPS` frame-rate cap (`vSyncCount = 0`).

## Measured Unity Player Benchmark (`Screenshots/Unity/Player/performance.txt`)

| Scenario | Resolution & Preset | Frames | Avg FPS | Worst 2-Frame FPS | CPU Frame Time | GPU Frame Time | Draw Calls | SetPass Calls | Triangles | Total Used Memory | Texture Memory | GC / Frame | Physics.Simulate |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Stationary cockpit (`Kestrel GT`) | `1280x720` Low (30 cap) | 90 | **29.99** | **29.74** | `33.34 ms` | **`17.77 ms`** | `452.42` | `44.75` | `998,108` | `692.06 MB` | `29.72 MB` | `742.67 B` | `1.38 ms` |
| Driving coastal boulevard (`Kestrel GT`, `0.75` throttle) | `1280x720` Low (30 cap) | 120 | **29.04** | `9.23` *(1 chunk-activation hitch; prior clean run `29.61`)* | `34.43 ms` | **`15.22 ms`** | `466.33` | `39.83` | `1,008,439` | `692.49 MB` | `29.72 MB` | `742.67 B` | `1.49 ms` |

## Live Interactive Preset Comparison (`Screenshots/Unity/Manual/`)

- **720p Low (Driving Kestrel GT & Riding Krait 1000)**: HUD reported **`30 FPS (Low)`** steadily while accelerating (`69–71 km/h`), steering, running wipers, and rendering the `192x76` rear mirror (`02_Drive_KestrelGT.png`, `03_Ride_Krait1000.png`).
- **720p Medium (Live Toggle while riding Krait 1000)**: HUD reported **`17 FPS (Med)`** (`06_MediumLive.png`) with `SSAO`, `HDR + Bloom + ACES`, `2x MSAA`, `2048` 2-cascade soft shadows, `384x216` planar ocean reflections (every 3 frames), and realtime reflection probe enabled on this `512 MB` integrated Radeon GPU.

## Hardware & Stability Findings

1. **Prior Laptop Freeze Root Cause Resolved**: During earlier profiling, running **Unity Editor Play Mode** alongside the **Medium preset** (`SSAO + Planar RT + ReflectionProbe + 60 FPS cap`) triggered a GPU TDR (`D3D12Fence::Wait Device removal`) on the integrated `512 MB` UMA GPU. Closing the Editor before launching standalone builds and defaulting startup to `Low (720p, 30 FPS cap)` keeps GPU time at `15.2–17.8 ms` (well inside the `33.33 ms` 30 FPS budget) and system RAM usage under `700 MB` inside the player.
2. **Occasional Streaming / Activation Hitch**: `Coast.Stream` (`900 m` chunks every 30 frames) and `City` lot activation (`760 m` every 15 frames) can produce a single-frame spike (seen as `9.23 FPS` worst-2-frame outlier in the 120-frame driving window above).
3. **1080p / High Recommendations**: Do not run `Medium` or `High` at `1080p` on this integrated `Ryzen 5 7520U` GPU; `720p Low` (`30 FPS` cap) is the verified smooth baseline on this hardware, while `Medium`/`High` presets target discrete GPUs.
