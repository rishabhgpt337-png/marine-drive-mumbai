param([string]$Python="python")
$ErrorActionPreference="Stop"
Push-Location $PSScriptRoot
try {
 $panda=& $Python -c "import panda3d,os;print(os.path.dirname(panda3d.__file__))"
 $temp=Join-Path ([IO.Path]::GetTempPath()) "MarineDrive-Standalone"
 New-Item -ItemType Directory -Force $temp | Out-Null
 $modules=@()
 foreach ($dll in 'libpandagl.dll','libp3openal_audio.dll') {$modules+=@('--add-binary',"$panda\$dll;panda3d")}
 & $Python -m PyInstaller --noconfirm --windowed --onedir --name MarineDriveMumbai --noupx --distpath "$temp/dist" --workpath "$temp/build" --specpath $temp --exclude-module numpy --exclude-module tkinter --exclude-module PIL --hidden-import direct.showbase.ShowBase --add-data "$pwd/GIS/centerline.csv;." --add-data "$pwd/Fallback/shops.png;." --add-data "$pwd/Fallback/sky.frag;." --add-data "$pwd/Fallback/sfx;sfx" @modules "$pwd/Fallback/main.py"
 if ($LASTEXITCODE -ne 0) {throw "Packaging failed"}
 New-Item -ItemType Directory -Force Builds/Windows | Out-Null
 Copy-Item "$temp/dist/MarineDriveMumbai/*" Builds/Windows -Recurse -Force
} finally {Pop-Location}
