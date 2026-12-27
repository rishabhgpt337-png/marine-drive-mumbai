# Build verification

## Windows fallback

Builds/Windows/MarineDriveMumbai.exe and _internal constitute a Windows x64 PyInstaller folder release. The opening scene loads locally. A normal launch displayed the live sunset menu. Tests/Walkthrough.ps1 also ran this executable with --test and completed frame 710 with PASS. The automated path calls gameplay input handlers, places the walker next to the vehicles, and changes weather and viewpoints programmatically. It does not send physical keyboard events. At frame 135 the Kestrel reached 29.5 km/h. At frame 220 the Krait reached 36.0 km/h. Later the steering check changed heading and the brake sample went from 57.7 to 21.5 km/h.

The 12 PNGs in Screenshots are engine output from this run. Night uses a raised photo camera. Streetlights is taken at walking height. Tests/Walkthrough.log contains frame and memory results. Manual input, external controllers and audible playback were not independently verified. The live test window reported user activity so further injected input was stopped.

## Unity

Installed Unity 6000.3.5f2 returned code 198 before project import on multiple attempts including BuildUnity.ps1. Hub reported no active user entitlement. Unity's Roslyn compiler 4.3.1 compiled the runtime and Editor scripts with UNITY_EDITOR and ENABLE_LEGACY_INPUT_MANAGER defined using installed Unity and cached URP assembly references. This does not validate the scene import, shader compilation, PlayerSettings, physics or final player. No Unity binary was produced.
