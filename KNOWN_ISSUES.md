# Known Issues & Remaining Limitations

1. **Hardware Ceiling on Medium / High Presets**:
   - On the test laptop (`AMD Ryzen 5 7520U`, integrated `AMD Radeon(TM) Graphics` `512 MB` UMA, `15.24 GB` RAM), `Low (720p, 30 FPS cap)` maintains `29–30 FPS` (`~15–18 ms` GPU). Switching to `Medium` (`SSAO + Bloom + ACES + 2x MSAA + 2048 soft shadows + Planar ocean RT + Realtime reflection probe`) drops live driving performance to ~`17 FPS` (`06_MediumLive.png`). Never run `Medium`/`High` Play Mode with the Unity Editor open on this integrated GPU (caused an earlier `D3D12Fence::Wait` GPU TDR freeze).
2. **HDR Road Specular Noise on Medium/High**:
   - Enabling `HDR` + `Bloom` on `Medium` can produce faint 1-pixel specular sparkles along grazing-angle `asphalt_02` normal micro-facets (`06_MediumLive.png`).
3. **Streaming / Chunk Activation Single-Frame Hitches**:
   - `Coast.Stream` (`900 m` radius) and `City` lot activation (`760 m` radius) toggle multi-mesh chunks synchronously (`SetActive`), occasionally causing a single-frame dip (`9.23 FPS` worst 2 frames in the final 120-frame driving sample, though average remained `29.04 FPS`).
4. **Representative City & Original Fictional Vehicles**:
   - The coastal centerline follows OpenStreetMap GIS data (`GIS/centerline.csv`, ODbL 1.0), and the Nariman Point to Girgaon Chowpatty promenade, tetrapods, BEST double-decker buses, Kaali-Peeli taxis, and auto-rickshaws are represented cleanly, while inland cross-streets, building interiors, and side neighborhoods remain closed procedural backdrops.
   - Vehicles are original unbranded high-detail Blender/Unity assets (**Kestrel GT** and **Krait 1000**) rather than licensed commercial Porsche/Kawasaki trademarks.
5. **Development Build Flag & 4K Offline Renders**:
   - `Builder.Windows()` currently enables `BuildOptions.Development` (for telemetry/profiler verification, showing the small `Development Build` watermark in the bottom-right corner); remove `BuildOptions.Development` in `Builder.cs` for final shipping distribution.
   - 4K offline Blender Cycles cinematic renders (`Blender/Coupe.blend`, `Blender/Superbike.blend`) were intentionally deferred on this laptop to avoid GPU/memory pressure.
6. **Input / Save / Physics Scope**:
   - `Testing.cs` verifies automated dry/wet acceleration, braking, reverse, emergency steering, 80 mm curb/barrier collision, and reset; manual keyboard driving (`W/A/S/D`, `Tab`, `M`, `L`, `V`, `Esc`, `F3`) was verified via `manual_drive.ps1`. Physical hardware gamepads/steering wheels were not attached or hardware-tested.
   - Fast travel in the Coastal Map (`M`) respawns the player on foot at the selected station (`60`, `1980`, `2640`, `3540 m`); vehicles stay where parked (`Tab` switches back into them).
