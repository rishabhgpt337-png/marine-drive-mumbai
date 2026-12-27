# Resume development

Start at this directory. Keep Builds/Windows intact. Source control excludes binary releases and editor cache. See BUILD_STATUS.md and the captured tests.

## Unity path

The editor is installed at C:\Program Files\Unity\Hub\Editor\6000.3.5f2\Editor\Unity.exe. After license activation by the account owner, run .\BuildUnity.ps1 in PowerShell. It runs Builder.Setup and Builder.Windows sequentially against UnityProject. Setup creates the URP assets, Lit resources and input settings. The MarineDrive scene contains a World bootstrap and builds the environment at runtime. Check Builds/Logs. A successful player should appear at Builds/UnityWindows/MarineDriveMumbai.exe. Never open two Editors against the project simultaneously.

## Playable fallback

The isolated Python interpreter is ..\..\work\venv\Scripts\python.exe relative to this folder. Run it with Fallback/main.py for development. Recreate with Python 3.12 x64 and Tests/requirements.txt if needed. Close the game before repackaging. Run .\BuildFallback.ps1 -Python (Resolve-Path ..\..\work\venv\Scripts\python.exe).Path then .\Tests\Walkthrough.ps1. The latter replaces the test captures and log, using a separate save in Screenshots. A normal player save stays under LocalAppData.

Fallback/geo.py reads GIS/centerline.csv. The city, road and ride modules produce meshes at runtime. Blender/MarineLines.blend is an editable sample of the procedural city models. Fallback/sound.py can rebake the WAV effects when executed directly. No network is needed at play time.
