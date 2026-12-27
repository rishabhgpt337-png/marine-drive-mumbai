$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$exe = Join-Path $root 'Builds/Windows/MarineDriveMumbai.exe'
$out = Join-Path $root 'Screenshots'
New-Item -ItemType Directory -Force $out | Out-Null
$p = Start-Process -FilePath $exe -ArgumentList "--test `"$out`"" -WindowStyle Hidden -PassThru
$max=0
while (-not $p.HasExited) {
  Start-Sleep -Milliseconds 200
  $p.Refresh()
  if (-not $p.HasExited) {$max=[math]::Max($max,$p.WorkingSet64)}
}
$run = Get-Content (Join-Path $out 'run.log')
$run | Set-Content (Join-Path $PSScriptRoot 'Walkthrough.log')
"Sampled peak working set MiB $([Math]::Round($max / 1MB,1))" | Add-Content (Join-Path $PSScriptRoot 'Walkthrough.log')
if ($p.ExitCode -ne 0 -or $run[-1] -ne 'PASS'){throw 'Walkthrough failed. See run.log.'}
Get-Content (Join-Path $PSScriptRoot 'Walkthrough.log')
