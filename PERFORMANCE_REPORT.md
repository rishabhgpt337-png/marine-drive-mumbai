# Windows alpha performance

AMD Ryzen 5 7520U, integrated Radeon, Windows 11, 16 GB RAM. Panda3D hardware OpenGL, v-sync requested, windowed, no MSAA. [Raw log](Tests/Walkthrough.log)

| Client resolution | Sample frames | Mean FPS | 95th percentile frame time |
|---|---:|---:|---:|
| 1280 × 720 | 189 | 48.28 | 24.53 ms |
| 1600 × 900 | 90 | 36.45 | 31.34 ms |
| 1920 × 1080 | 90 | 30.63 | 37.11 ms |

The automated walkthrough averaged 35.22 FPS including PNG captures after 12 initial frames. The process peaked at 511.2 MiB working set in 200 ms sampling. These values exclude Unity and other system processes.

The 720p sample includes motorcycle acceleration, steering and braking. Higher resolutions were sampled after the braking sequence from the motorcycle view, with a settling period after resizing. They show achievable frame times in one area. They do not measure sustained frame rates across the map or isolate the cost of individual features. 1080p exceeded 33.3 ms at the 95th percentile. Use 720p on this machine.

The fallback uses shared geometry, chunked terrain, distance limits on facades, traffic and pedestrians, a single procedural sky and ocean pass, batched lamp halos, analytic light pools and shadows, and one low-resolution rear camera per active ride. There are no Unity profiler or dedicated graphics memory usage measurements.
