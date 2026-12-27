param(
    [string] $Editor = "$env:ProgramFiles\Unity\Hub\Editor\6000.3.5f2\Editor\Unity.exe"
)
$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $Editor -PathType Leaf)) { throw "Unity Editor not found at $Editor. Pass -Editor with an installed Unity 6.3 LTS executable." }
$project = Join-Path $PSScriptRoot 'UnityProject'
$logs = Join-Path $PSScriptRoot 'Builds\Logs'
New-Item -ItemType Directory -Path $logs -Force | Out-Null
foreach ($action in 'Setup','Windows') {
    $log = Join-Path $logs "Unity-$action.log"
    $arguments = "-batchmode -quit -projectPath `"$project`" -buildTarget Win64 -executeMethod Builder.$action -logFile `"$log`""
    Write-Host "Running Unity Builder.$action"
    $process = Start-Process -FilePath $Editor -ArgumentList $arguments -Wait -PassThru -WindowStyle Hidden
    if ($process.ExitCode -ne 0) {
        if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log -Tail 20 }
        throw "Unity $action failed with exit code $($process.ExitCode). Check $log"
    }
}
$exe = Join-Path $PSScriptRoot 'Builds\UnityWindows\MarineDriveMumbai.exe'
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw "Missing Unity executable at $exe" }
Write-Host "Ready at $exe"
