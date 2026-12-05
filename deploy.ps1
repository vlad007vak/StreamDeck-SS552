# Wdrozenie ss552.exe: testy -> publish do %LOCALAPPDATA%\StreamDeckSS552\app -> skroty .lnk
#   -> plugin Stream Station (D16): Wlad zamyka Stream Station z zasobnika -> kopia StreamDock -> folder pluginu + manifest -> profil SS-552 (D26) -> start
# Uzycie (zwykly uzytkownik, bez admina):  powershell -ExecutionPolicy Bypass -File deploy.ps1
param(
    [string]$Cel = (Join-Path $env:LOCALAPPDATA 'StreamDeckSS552\app')
)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

dotnet test Ss552.slnx -nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Testy nie przeszly - nie wdrazam.' }

dotnet publish src/Ss552/Ss552.csproj -c Release -o $Cel -nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish nie powiodl sie (czy ss552.exe nie jest wlasnie uruchomiony?).' }

$exe = Join-Path $Cel 'ss552.exe'
$p = Start-Process -FilePath $exe -ArgumentList 'shortcuts' -Wait -PassThru
if ($p.ExitCode -ne 0) { throw "ss552 shortcuts: kod $($p.ExitCode) - szczegoly w $env:APPDATA\StreamDeckSS552\log.txt" }

# --- plugin Stream Station (D16, D18); cudzych pluginow i profili nie zmienia ---
$sd     = Join-Path $env:APPDATA 'HotSpot\StreamDock'
$plugin = Join-Path $sd 'plugins\local.ss552.sdPlugin'
$sonda  = Join-Path $sd 'plugins\local.ss552.sonda.sdPlugin'
$kopie  = Join-Path $env:APPDATA 'StreamDeckSS552\kopie'
$stamp  = Get-Date -Format 'yyyy-MM-dd_HHmmss'
$ss     = 'C:\Program Files (x86)\Redragon Stream Station\Redragon Stream Station.exe'

# exe pluginu jest zajety, dopoki dziala Stream Station
if (Get-Process 'Redragon Stream Station' -ErrorAction SilentlyContinue) {
    Write-Host 'Zamknij Stream Station z zasobnika (Wyjdz) - czekam do 3 min...'
    Wait-Process 'Redragon Stream Station' -Timeout 180
}
try {
    # plugin konczy sie sam po zamknieciu WebSocketu (D12)
    Get-Process ss552 -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$plugin\*" } | Wait-Process -Timeout 10


    # kopia bez pamieci podrecznych (robocopy: kod < 8 = sukces)
    robocopy $sd (Join-Path $kopie "StreamDock_$stamp") /E /XD WebCache storecache dumps logs /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "robocopy: kod $LASTEXITCODE - nic nie instaluje" }

    if (Test-Path $sonda) { Move-Item $sonda (Join-Path $kopie "local.ss552.sonda.sdPlugin_$stamp") } # D18: nie usuwac

    New-Item -ItemType Directory -Force $plugin | Out-Null
    Copy-Item (Join-Path $Cel '*') $plugin -Recurse -Force
    $p = Start-Process -FilePath (Join-Path $plugin 'ss552.exe') -ArgumentList 'plugin-manifest', "`"$plugin`"" -Wait -PassThru
    if ($p.ExitCode -ne 0) { throw "ss552 plugin-manifest: kod $($p.ExitCode)" }

    # profil SS-552 (D26): Stream Station zamknieta, kopia zrobiona wyzej
    $p = Start-Process -FilePath $exe -ArgumentList 'profile', "`"$sd`"" -Wait -PassThru
    if ($p.ExitCode -ne 0) { throw "ss552 profile: kod $($p.ExitCode) - szczegoly w $env:APPDATA\StreamDeckSS552\log.txt" }
}
finally {
    Start-Process $ss # Stream Station wraca takze po bledzie
}

Write-Host "Wdrozone:  $exe"
Write-Host "Plugin:    $plugin"
Write-Host "Kopia:     $kopie\StreamDock_$stamp"
Write-Host "Skroty:    $env:APPDATA\StreamDeckSS552\skroty"
Write-Host "Konfig:    $env:APPDATA\StreamDeckSS552\config.json"
