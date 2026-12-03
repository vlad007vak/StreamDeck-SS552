# Sonda E3.0: publish -> Wlad zamyka Stream Station -> kopia zapasowa StreamDock -> nowy folder pluginu -> start Stream Station
# Tylko po "да" Wlada (SPEC §5.8). Cudzych pluginow i profili nie zmienia. Log sondy: %APPDATA%\StreamDeckSS552\sonda.log
$ErrorActionPreference = 'Stop'
$sd   = Join-Path $env:APPDATA 'HotSpot\StreamDock'
$cel  = Join-Path $sd 'plugins\local.ss552.sonda.sdPlugin'
$kopia = Join-Path $env:APPDATA ('StreamDeckSS552\kopie\StreamDock_' + (Get-Date -Format 'yyyy-MM-dd_HHmmss'))
$ss   = 'C:\Program Files (x86)\Redragon Stream Station\Redragon Stream Station.exe'
$pub  = Join-Path $PSScriptRoot 'publish'

dotnet publish (Join-Path $PSScriptRoot 'Sonda.csproj') -c Release -o $pub -nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish nie powiodl sie' }
$p = Start-Process (Join-Path $pub 'sonda.exe') -ArgumentList '--ikony', "`"$pub`"" -Wait -PassThru
if ($p.ExitCode -ne 0) { throw "sonda --ikony: kod $($p.ExitCode)" }

if (Get-Process 'Redragon Stream Station' -ErrorAction SilentlyContinue) {
    Write-Host 'Zamknij Stream Station z zasobnika (Wyjdz) - czekam do 3 min...'
    Wait-Process 'Redragon Stream Station' -Timeout 180
}

# Kopia bez pamieci podrecznych (robocopy: kod < 8 = sukces)
robocopy $sd $kopia /E /XD WebCache storecache dumps logs /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw "robocopy: kod $LASTEXITCODE - nic nie instaluje" }

New-Item -ItemType Directory -Force $cel | Out-Null
Copy-Item (Join-Path $pub '*') $cel -Recurse -Force
Start-Process $ss

Write-Host "Kopia:   $kopia"
Write-Host "Plugin:  $cel"
Write-Host "Log:     $env:APPDATA\StreamDeckSS552\sonda.log"
