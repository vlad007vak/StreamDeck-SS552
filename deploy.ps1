# Wdrozenie ss552.exe: testy -> publish do %LOCALAPPDATA%\StreamDeckSS552\app -> skroty .lnk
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

Write-Host "Wdrozone:  $exe"
Write-Host "Skroty:    $env:APPDATA\StreamDeckSS552\skroty"
Write-Host "Konfig:    $env:APPDATA\StreamDeckSS552\config.json"
