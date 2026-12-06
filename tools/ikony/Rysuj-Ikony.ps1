# Rysuje ikony SS-552 z glifów SVG przez Edge headless (SPEC D22).
#   .\Rysuj-Ikony.ps1 -Podglad      -> tools\ikony\podglad.png (wybrane ikony, oba warianty)
#   .\Rysuj-Ikony.ps1 -Wariant A    -> assets\ikony\<nazwa>.png (wszystkie z ikony.csv)
#   -Nazwy a,b      -> tylko te ikony (reszta plikow nietknieta); z -Podglad: podglad tylko wariantu -Wariant do -PlikPodgladu
param(
    [switch]$Podglad,
    [ValidateSet('A', 'B')][string]$Wariant = 'A',
    [string[]]$Nazwy,
    [string]$PlikPodgladu = 'podglad.png',
    [string]$Wyjscie = (Join-Path $PSScriptRoot '..\..\assets\ikony')
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$tu = $PSScriptRoot
$tmp = Join-Path $env:TEMP 'ss552-ikony'
$edge = @("${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe",
          "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe") |
        Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw 'Nie znaleziono msedge.exe' }

$akcenty  = @{ glowna = '#8B5CF6'; gry = '#22C55E'; system = '#3B82F6'; nauka = '#F59E0B'; kod = '#06B6D4'
              zielony = '#22C55E'; czerwony = '#EF4444'; szary = '#6B7280'   # stany (czesc 6, D39)
              'gry-ciemny' = '#2F6B45' }   # cooler-off (czesc 7, D56, wybor Wlada)
$rozmiary = @{ K = @(126, 126); P = @(176, 112) }   # K = przycisk, P = pasek nad pokrętłem
$opisy    = @{ A = 'A - grafit, glif w kolorze strony'; B = 'B - kafel w kolorze strony, bialy glif' }

$ikony = @(Import-Csv (Join-Path $tu 'ikony.csv') -Delimiter ';')
$dupl = $ikony | Group-Object nazwa | Where-Object Count -gt 1
if ($dupl) { throw "Powtorzone nazwy: $($dupl.Name -join ', ')" }

function Get-Glif([string]$glif) {
    $plik = Join-Path $tu "glify\$glif.svg"
    $svg = [IO.File]::ReadAllText($plik)
    $vb = [regex]::Match($svg, 'viewBox="([^"]+)"').Groups[1].Value
    $d = @([regex]::Matches($svg, '<path[^>]*\sd="([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
    if (-not $vb -or $d.Count -eq 0) { throw "Zly glif: $plik" }
    # Simple Icons wypelniaja cale 24x24 - margines jak w Fluent
    if ($glif -like 'simple/*') { $vb = '-2 -2 28 28' }
    [pscustomobject]@{ ViewBox = $vb; Paths = $d }
}

function New-Kafel($ikona, [string]$war, [int]$x, [int]$y, [int]$nr) {
    if (-not $akcenty.ContainsKey($ikona.akcent)) { throw "Zly akcent: $($ikona.nazwa)" }
    if (-not $rozmiary.ContainsKey($ikona.format)) { throw "Zly format: $($ikona.nazwa)" }
    $w, $h = $rozmiary[$ikona.format]
    $g = Get-Glif $ikona.glif
    $px = if ($ikona.format -eq 'P') { 66 } else { 76 }
    $sciezki = ($g.Paths | ForEach-Object { "<path d=`"$_`"/>" }) -join ''
    if ($ikona.dodatki -eq 'skos') {
        # przekreslenie: wyciecie w glifie + cienka kreska (dziala na kazdym tle)
        $sciezki = "<mask id=`"m$nr`"><rect x=`"-4`" y=`"-4`" width=`"32`" height=`"32`" fill=`"#fff`"/>" +
                   "<line x1=`"3`" y1=`"3`" x2=`"21`" y2=`"21`" stroke=`"#000`" stroke-width=`"5`" stroke-linecap=`"round`"/></mask>" +
                   "<g mask=`"url(#m$nr)`">$sciezki</g>" +
                   "<line x1=`"3.5`" y1=`"3.5`" x2=`"20.5`" y2=`"20.5`" stroke=`"currentColor`" stroke-width=`"2`" stroke-linecap=`"round`"/>"
    }
    $odznaka = ''
    if ($ikona.dodatki -like 'odznaka:*') {
        # maly przekreslony glif w rogu, czerwony (np. "brak sluchawek")
        $o = Get-Glif ($ikona.dodatki -replace '^odznaka:', '')
        $os = ($o.Paths | ForEach-Object { "<path d=`"$_`"/>" }) -join ''
        $odznaka = "<div class=`"o`" style=`"--a:$($akcenty.czerwony)`"><svg width=`"30`" height=`"30`" viewBox=`"$($o.ViewBox)`" fill=`"currentColor`">" +
                   "<mask id=`"o$nr`"><rect x=`"-4`" y=`"-4`" width=`"32`" height=`"32`" fill=`"#fff`"/>" +
                   "<line x1=`"3`" y1=`"3`" x2=`"21`" y2=`"21`" stroke=`"#000`" stroke-width=`"5`" stroke-linecap=`"round`"/></mask>" +
                   "<g mask=`"url(#o$nr)`">$os</g><line x1=`"3.5`" y1=`"3.5`" x2=`"20.5`" y2=`"20.5`" stroke=`"currentColor`" stroke-width=`"2`" stroke-linecap=`"round`"/></svg></div>"
    }
    $html = "<div class=`"k $war`" style=`"left:${x}px;top:${y}px;width:${w}px;height:${h}px;--a:$($akcenty[$ikona.akcent])`">" +
            "<svg width=`"$px`" height=`"$px`" viewBox=`"$($g.ViewBox)`" fill=`"currentColor`">$sciezki</svg>$odznaka</div>"
    [pscustomobject]@{ Nazwa = $ikona.nazwa; X = $x; Y = $y; W = $w; H = $h; Html = $html }
}

function Invoke-Arkusz([object[]]$kafle, [string]$dodatkowe, [int]$W, [int]$H, [string]$png) {
    New-Item -ItemType Directory -Force $tmp | Out-Null
    $html = @"
<!DOCTYPE html><html><head><meta charset="utf-8"><style>
html,body{margin:0;width:${W}px;height:${H}px;overflow:hidden;background:#0b0b0d;font:600 16px 'Segoe UI',sans-serif;color:#d4d6dc}
.k{position:absolute;display:flex;align-items:center;justify-content:center;overflow:hidden}
.A{background:radial-gradient(circle at 50% 42%,color-mix(in srgb,var(--a) 18%,#2b2e35) 0%,#15171b 78%);color:var(--a)}
.A svg{filter:drop-shadow(0 0 6px color-mix(in srgb,var(--a) 70%,transparent))}
.B{background:linear-gradient(150deg,color-mix(in srgb,var(--a) 72%,#fff) 0%,var(--a) 48%,color-mix(in srgb,var(--a) 62%,#000) 100%);color:#fff}
.B svg{filter:drop-shadow(0 2px 3px rgba(0,0,0,.38))}
.t{position:absolute}
.o{position:absolute;right:8px;bottom:8px;width:42px;height:42px;border-radius:50%;background:#15171b;display:flex;align-items:center;justify-content:center;color:var(--a)}
</style></head><body>
$(($kafle | ForEach-Object Html) -join "`n")
$dodatkowe
</body></html>
"@
    $plik = Join-Path $tmp 'arkusz.html'
    [IO.File]::WriteAllText($plik, $html, (New-Object Text.UTF8Encoding $false))
    $start = Get-Date
    $argumenty = @('--headless=new', '--disable-gpu', '--hide-scrollbars', '--no-first-run',
        '--no-default-browser-check', '--disable-extensions', '--force-device-scale-factor=1',
        "--window-size=$W,$H", "--user-data-dir=`"$(Join-Path $tmp 'edge')`"",
        "--screenshot=`"$png`"", ([Uri]$plik).AbsoluteUri)
    $p = Start-Process -FilePath $edge -ArgumentList $argumenty -PassThru -WindowStyle Hidden
    if (-not $p.WaitForExit(60000)) { $p.Kill(); throw 'Edge nie skonczyl w 60 s' }
    if (-not (Test-Path $png) -or (Get-Item $png).LastWriteTime -lt $start) { throw 'Edge nie zapisal zrzutu' }
    $img = [Drawing.Image]::FromFile($png)
    $ok = $img.Width -eq $W -and $img.Height -eq $H
    $img.Dispose()
    if (-not $ok) { throw "Zrzut ma zly rozmiar (oczekiwano ${W}x${H})" }
}

if ($Podglad) {
    $wybrane = if ($Nazwy) { $Nazwy } else { 'mic', 'deafen', 'app-claude', 'folder-gry', 'app-steam', 'lock', 'folder-nauka', 'git-status', 'knob-spotify' }
    $warianty = if ($Nazwy) { @($Wariant) } else { 'A', 'B' }
    $kafle = @(); $teksty = ''; $nr = 0; $y = 20
    foreach ($war in $warianty) {
        $teksty += "<div class=`"t`" style=`"left:24px;top:${y}px`">$($opisy[$war])</div>"
        $x = 24; $y += 30
        foreach ($n in $wybrane) {
            $ik = $ikony | Where-Object nazwa -eq $n
            if (-not $ik) { throw "Brak w ikony.csv: $n" }
            $k = New-Kafel $ik $war $x $y ($nr++)
            $kafle += $k; $x += $k.W + 16
        }
        $y += 126 + 26
    }
    $png = Join-Path $tu $PlikPodgladu
    Invoke-Arkusz $kafle $teksty ($x + 8) $y $png
    Write-Output "Podglad: $png"
    return
}

# Pelny zestaw: arkusz w siatce, potem wycinanie kafli
if ($Nazwy) {
    $brak = $Nazwy | Where-Object { $_ -notin $ikony.nazwa }
    if ($brak) { throw "Brak w ikony.csv: $($brak -join ', ')" }
    $ikony = @($ikony | Where-Object { $_.nazwa -in $Nazwy })
}
$kol = 10; $kafle = @(); $i = 0
foreach ($ik in $ikony) {
    $kafle += New-Kafel $ik $Wariant (($i % $kol) * 186) ([math]::Floor($i / $kol) * 136) $i
    $i++
}
$W = $kol * 186; $H = [math]::Ceiling($ikony.Count / $kol) * 136
$arkusz = Join-Path $tmp 'arkusz.png'
Invoke-Arkusz $kafle '' $W $H $arkusz

New-Item -ItemType Directory -Force $Wyjscie | Out-Null
$bmp = [Drawing.Bitmap]::FromFile($arkusz)
try {
    foreach ($k in $kafle) {
        $wyc = $bmp.Clone((New-Object Drawing.Rectangle $k.X, $k.Y, $k.W, $k.H), [Drawing.Imaging.PixelFormat]::Format24bppRgb)
        $wyc.Save((Join-Path $Wyjscie "$($k.Nazwa).png"), [Drawing.Imaging.ImageFormat]::Png)
        $wyc.Dispose()
    }
} finally { $bmp.Dispose() }
Write-Output "Zapisano $($kafle.Count) ikon (wariant $Wariant) do $((Resolve-Path $Wyjscie).Path)"
