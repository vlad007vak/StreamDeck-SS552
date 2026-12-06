# E7.1 (SPEC D57): jednorazowy kontrolowany zapis Cooler Boost przy Wladzie. Uruchomic jako administrator, poza Claude.
# Zmienia TYLKO bit 7 bajtu EC 0x98: Set_Data([0x98, bajt]) jak MSI Center (SPEC 7.0, Z5).
# Przebieg: odczyt (bit 7 musi byc 0) -> wl. -> odczyt -> 30 s obserwacji -> wyl. (biezacy bajt z wyczyszczonym bitem 7) -> odczyt.
param(
    [int]$Sekundy = 30,
    [string]$Log = (Join-Path $PSScriptRoot 'cooler-boost-zapis.log')
)
$ErrorActionPreference = 'Stop'
$Adres = [byte]0x98

function Write-Log([string]$tekst) {
    $linia = '{0:HH:mm:ss.fff}  {1}' -f (Get-Date), $tekst
    Write-Host $linia
    Add-Content -Path $Log -Value $linia -Encoding UTF8
}

function Format-Bajty([byte[]]$b, [int]$ile = 4) {
    if (-not $b) { return '(brak)' }
    ($b | Select-Object -First $ile | ForEach-Object { '{0:X2}' -f $_ }) -join ' '
}

# Wszystkie metody MSI_ACPI: wejscie i wyjscie Package_32; wyjscie [0] = powodzenie (0 = blad)
function Invoke-Msi([string]$metoda, [byte[]]$poczatek) {
    $wejscie = New-Object byte[] 32
    [Array]::Copy($poczatek, $wejscie, $poczatek.Length)
    $dane = New-CimInstance -Namespace root/WMI -ClassName Package_32 -ClientOnly -Property @{ Bytes = $wejscie }
    $wynik = Invoke-CimMethod -InputObject $script:acpi -MethodName $metoda -Arguments @{ Data = $dane }
    [byte[]]$wynik.Data.Bytes
}

function Read-Bajt {
    $b = Invoke-Msi 'Get_Data' @($Adres)
    if ($b.Count -lt 2 -or $b[0] -eq 0) { throw "Get_Data(0x98) nieudany: $(Format-Bajty $b)" }
    $b[1]
}

function Write-Bajt([byte]$wartosc) {
    $b = Invoke-Msi 'Set_Data' @($Adres, $wartosc)
    if ($b.Count -lt 1 -or $b[0] -eq 0) { throw "Set_Data(0x98, 0x$('{0:X2}' -f $wartosc)) nieudany: $(Format-Bajty $b)" }
    Write-Log ('Set_Data(0x98, 0x{0:X2}) -> {1}' -f $wartosc, (Format-Bajty $b))
}

$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) { throw 'Uruchom jako administrator.' }
$script:acpi = Get-CimInstance -Namespace root/WMI -ClassName MSI_ACPI | Select-Object -First 1

Write-Log "=== Start E7.1, obserwacja $Sekundy s"
$start = Read-Bajt
Write-Log ('Bajt wyjsciowy: 0x{0:X2} (bit7={1})' -f $start, ($start -shr 7))
if ($start -band 0x80) { Write-Log 'STOP: Cooler Boost juz wlaczony - wylacz go w MSI Center i uruchom ponownie.'; return }

$zapisano = $false
try {
    $cel = [byte]($start -bxor 0x80)
    $zapisano = $true # przed zapisem: blad po stronie EC moze i tak ustawic bit
    Write-Bajt $cel
    $po = Read-Bajt
    Write-Log ('Po zapisie: 0x{0:X2} - {1}' -f $po, $(if ($po -eq $cel) { 'OK' } else { "ROZNICA (oczekiwano 0x$('{0:X2}' -f $cel))" }))
    Write-Host ''
    Write-Host ">>> Cooler Boost WLACZONY przez skrypt. Sprawdz w MSI Center, czy przelacznik pokazuje wl. ($Sekundy s)." -ForegroundColor Yellow
    Write-Host ''
    $koniec = (Get-Date).AddSeconds($Sekundy)
    $poprzedni = $po
    while ((Get-Date) -lt $koniec) {
        Start-Sleep -Seconds 2
        $teraz = Read-Bajt
        if ($teraz -ne $poprzedni) { Write-Log ('ZMIANA bajtu: 0x{0:X2} -> 0x{1:X2} (ktos inny pisze do EC)' -f $poprzedni, $teraz); $poprzedni = $teraz }
        $fan = Invoke-Msi 'Get_Fan' @([byte]0)
        Write-Log ('Bajt 0x{0:X2} | Get_Fan: {1}' -f $teraz, (Format-Bajty $fan 3))
    }
}
finally {
    # Przywrocenie: biezacy bajt z wyczyszczonym bitem 7 (inne bity zostaja, jakie sa w EC)
    if ($zapisano) {
        try {
            $teraz = Read-Bajt
            if ($teraz -band 0x80) { Write-Bajt ([byte]($teraz -band 0x7F)) } else { Write-Log 'Bit 7 juz wyczyszczony (ktos wylaczyl) - bez zapisu.' }
            $koncowy = Read-Bajt
            Write-Log ('Koniec: 0x{0:X2} (bit7={1}), wyjsciowy 0x{2:X2} - {3}' -f $koncowy, ($koncowy -shr 7), $start, $(if ($koncowy -eq $start) { 'jak na starcie' } else { 'INNY niz na starcie' }))
        } catch {
            Write-Log "BLAD przy przywracaniu: $($_.Exception.Message) - WYLACZ Cooler Boost w MSI Center."
        }
    }
    Write-Log '=== Koniec E7.1'
}
