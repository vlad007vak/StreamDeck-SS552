# Podglad ikony System 8 (czesc 8, E8.1, SPEC D66): SVG jak w przyszlym BatterySvg (tylko SVG Tiny),
# dwa warianty ukladu, stany Arctis i myszy. Zrzut przez Edge headless -> tools\ikony\podglad-bateria.png
#   .\Podglad-Bateria.ps1
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$tu = $PSScriptRoot
$tmp = Join-Path $env:TEMP 'ss552-ikony'
$edge = @("${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe",
          "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe") |
        Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw 'Nie znaleziono msedge.exe' }

# akcent stanu: System / niski poziom / niedostepne; tlo = 18 % akcentu z #2b2e35 (jak styl A)
$kolory = @{ system = @('#3B82F6', '#2E3D58'); nisko = @('#EF4444', '#4E3238'); szary = @('#6B7280', '#363A42') }
$tekstSzary = '#9AA0AA'
$sluchawki = [regex]::Match([IO.File]::ReadAllText((Join-Path $tu 'glify\fluent\headphones_24_filled.svg')), '\sd="([^"]+)"').Groups[1].Value

function Get-Znak([string]$urz, [string]$kolor) {
    if ($urz -eq 'arctis') { return "<path d=`"$sluchawki`" fill=`"$kolor`"/>" }
    # mysz: wlasny ksztalt (w Fluent nie ma myszy) - korpus, podzial przyciskow, kolko
    "<rect x=`"6`" y=`"2`" width=`"12`" height=`"20`" rx=`"6`" fill=`"$kolor`"/>" +
    "<line x1=`"12`" y1=`"2`" x2=`"12`" y2=`"9.5`" stroke=`"#15171B`" stroke-width=`"1.4`"/>" +
    "<line x1=`"6`" y1=`"9.5`" x2=`"18`" y2=`"9.5`" stroke=`"#15171B`" stroke-width=`"1.4`"/>" +
    "<rect x=`"10.9`" y=`"4.2`" width=`"2.2`" height=`"3.6`" rx=`"1.1`" fill=`"#15171B`"/>"
}

# $poziom: liczba 0-100, '—' albo 'нет HC'
function New-Svg([string]$urz, $poziom, [bool]$laduje, [int]$wariant) {
    $stan = if ($poziom -is [int]) { if ($poziom -le 20) { 'nisko' } else { 'system' } } else { 'szary' }
    $a, $tlo = $kolory[$stan]
    $g = if ($wariant -eq 1) { @{ x = 37; y = 12; s = 52 } } else { @{ x = 41; y = 10; s = 44 } }
    $cx = $g.x + $g.s / 2; $cy = $g.y + $g.s / 2; $sk = $g.s / 24
    $svg = '<svg xmlns="http://www.w3.org/2000/svg" width="126" height="126" viewBox="0 0 126 126">' +
        "<defs><radialGradient id=`"bg`" cx=`"0.5`" cy=`"0.42`" r=`"0.7`"><stop offset=`"0`" stop-color=`"$tlo`"/><stop offset=`"1`" stop-color=`"#15171B`"/></radialGradient>" +
        "<radialGradient id=`"glow`"><stop offset=`"0`" stop-color=`"$a`" stop-opacity=`"0.45`"/><stop offset=`"1`" stop-color=`"$a`" stop-opacity=`"0`"/></radialGradient></defs>" +
        '<rect width="126" height="126" fill="url(#bg)"/>' +
        "<circle cx=`"$cx`" cy=`"$cy`" r=`"$($g.s * 0.75)`" fill=`"url(#glow)`"/>" +
        "<g transform=`"translate($($g.x) $($g.y)) scale($sk)`">$(Get-Znak $urz $a)</g>"
    if ($laduje) {
        # blyskawica w prawym gornym rogu, biala
        $svg += '<g transform="translate(94 8) scale(1)"><polygon points="13,1 4,13.5 11,13.5 10,23 20,9.5 13,9.5" fill="#E6E7EB"/></g>'
    }
    $tekst = if ($poziom -is [int]) { "$poziom%" } else { $poziom }
    $kolorT = if ($poziom -is [int]) { $a } else { $tekstSzary }
    $rozm = if ($poziom -is [string] -and $poziom -eq 'нет HC') { 20 } elseif ($wariant -eq 1) { 38 } else { 30 }
    $yT = if ($wariant -eq 1) { 106 } else { 86 }
    $svg += "<text x=`"63`" y=`"$yT`" font-family=`"Arial`" font-size=`"$rozm`" font-weight=`"bold`" fill=`"$kolorT`" text-anchor=`"middle`">$tekst</text>"
    if ($wariant -eq 2) {
        $w = if ($poziom -is [int]) { [math]::Round(92 * $poziom / 100) } else { 0 }
        $svg += '<rect x="17" y="100" width="92" height="10" rx="5" fill="#2B2E35"/>'
        if ($w -gt 0) { $svg += "<rect x=`"17`" y=`"100`" width=`"$w`" height=`"10`" rx=`"5`" fill=`"$a`"/>" }
    }
    $svg + '</svg>'
}

$stany = @(
    @('arctis', 61, $false, 'Arctis 61 %'), @('arctis', 15, $false, 'Arctis 15 %'), @('arctis', 61, $true, 'Arctis ładowanie'),
    @('arctis', '—', $false, 'Arctis wyłączone'), @('arctis', 'нет HC', $false, 'brak HeadsetControl'),
    @('razer', 64, $false, 'Mysz 64 %'), @('razer', 100, $true, 'Mysz ładowanie'), @('razer', '—', $false, 'Mysz wyłączona'))
$opisy = @{ 1 = 'Wariant 1 — duży znak i duży procent'; 2 = 'Wariant 2 — mniejszy znak, procent i pasek poziomu' }

$html = ''; $y = 16
foreach ($war in 1, 2) {
    $html += "<div class=`"t`" style=`"left:24px;top:${y}px`">$($opisy[$war])</div>"; $y += 30; $x = 24
    foreach ($s in $stany) {
        $b64 = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes((New-Svg $s[0] $s[1] $s[2] $war)))
        $html += "<img style=`"left:${x}px;top:${y}px`" src=`"data:image/svg+xml;base64,$b64`">" +
                 "<div class=`"p`" style=`"left:${x}px;top:$($y + 132)px`">$($s[3])</div>"
        $x += 142
    }
    $y += 170
}
$W = 24 + $stany.Count * 142 + 8; $H = $y

New-Item -ItemType Directory -Force $tmp | Out-Null
$plik = Join-Path $tmp 'bateria.html'
[IO.File]::WriteAllText($plik, @"
<!DOCTYPE html><html><head><meta charset="utf-8"><style>
html,body{margin:0;width:${W}px;height:${H}px;overflow:hidden;background:#0b0b0d;font:600 16px 'Segoe UI',sans-serif;color:#d4d6dc}
img,.t,.p{position:absolute} img{width:126px;height:126px} .p{width:126px;text-align:center;font-size:12px;color:#9aa0aa}
</style></head><body>$html</body></html>
"@, (New-Object Text.UTF8Encoding $false))

$png = Join-Path $tu 'podglad-bateria.png'
$start = Get-Date
$argumenty = @('--headless=new', '--disable-gpu', '--hide-scrollbars', '--no-first-run', '--no-default-browser-check',
    '--disable-extensions', '--force-device-scale-factor=1', "--window-size=$W,$H",
    "--user-data-dir=`"$(Join-Path $tmp 'edge')`"", "--screenshot=`"$png`"", ([Uri]$plik).AbsoluteUri)
$p = Start-Process -FilePath $edge -ArgumentList $argumenty -PassThru -WindowStyle Hidden
if (-not $p.WaitForExit(60000)) { $p.Kill(); throw 'Edge nie skonczyl w 60 s' }
if (-not (Test-Path $png) -or (Get-Item $png).LastWriteTime -lt $start) { throw 'Edge nie zapisal zrzutu' }
Write-Output "Podglad: $png"
