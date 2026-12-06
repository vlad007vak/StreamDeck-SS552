# Zwiad Cooler Boost (SPEC, czesc 7): TYLKO ODCZYT przez WMI MSI_ACPI, zadnego Set_*.
# Uruchomic jako administrator (WMI MSI_ACPI bez admina: "Odmowa dostepu").
# W trakcie pomiaru w MSI Center wlaczyc Cooler Boost, odczekac ~10 s, wylaczyc.
# Co 10 s: Get_Fan(0) i Get_Temperature(0) - obroty potwierdzaja Cooler Boost, temperatura = czy EC podaje CPU (czesc 5).
# Hipoteza (msi-ec + napis w API_NB_Base Module.dll "EC address 0x98"): Cooler Boost = bit 7 bajtu EC 0x98,
# a Get_Data z podfunkcja 0x98 zwraca ten bajt w Bytes[1] (Bytes[0] = flaga powodzenia).
param(
    [int]$Sekundy = 300,
    [int]$OdstepMs = 2000,   # rzadko: metody ACPI MSI nie sa bezpieczne watkowo, rownolegle pyta MSI Center
    [string]$Log = (Join-Path $PSScriptRoot 'cooler-boost-odczyt.log')
)
$ErrorActionPreference = 'Stop'

function Write-Log([string]$tekst) {
    $linia = '{0:HH:mm:ss.fff}  {1}' -f (Get-Date), $tekst
    Write-Host $linia
    Add-Content -Path $Log -Value $linia -Encoding UTF8
}

function Format-Bajty([byte[]]$b, [int]$ile = 32) {
    if (-not $b) { return '(brak)' }
    ($b | Select-Object -First $ile | ForEach-Object { '{0:X2}' -f $_ }) -join ' '
}

function Get-Msi([string]$metoda, [Nullable[byte]]$podfunkcja) {
    $argumenty = @{}
    if ($null -ne $podfunkcja) {
        # Wszystkie metody wymagaja 32-bajtowego wejscia (dokumentacja jadra Linux, msi-wmi-platform)
        $wejscie = New-Object byte[] 32
        $wejscie[0] = $podfunkcja
        $argumenty.Data = New-CimInstance -Namespace root/WMI -ClassName Package_32 -ClientOnly -Property @{ Bytes = $wejscie }
    }
    $wynik = Invoke-CimMethod -InputObject $script:acpi -MethodName $metoda -Arguments $argumenty
    [byte[]]$wynik.Data.Bytes
}

$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) { throw 'Uruchom jako administrator.' }

$script:acpi = Get-CimInstance -Namespace root/WMI -ClassName MSI_ACPI | Select-Object -First 1
Write-Log "=== Start: $Sekundy s, co $OdstepMs ms, instancja $($acpi.InstanceName)"
Write-Log ('Get_WMI  : ' + (Format-Bajty (Get-Msi 'Get_WMI' $null) 4))
Write-Log ('Get_EC   : ' + (Format-Bajty (Get-Msi 'Get_EC' $null)))

$poprzedni = $null
$nastepnyOdczyt = Get-Date
$koniec = (Get-Date).AddSeconds($Sekundy)
while ((Get-Date) -lt $koniec) {
    try {
        $b = Get-Msi 'Get_Data' 0x98
        $stan = 'bajt[1]=0x{0:X2} bit7={1} | {2}' -f $b[1], (($b[1] -shr 7) -band 1), (Format-Bajty $b)
    } catch {
        $stan = 'BLAD: ' + $_.Exception.Message
    }
    if ($stan -ne $poprzedni) { Write-Log "Get_Data(0x98): $stan"; $poprzedni = $stan }
    if ((Get-Date) -ge $nastepnyOdczyt) {
        foreach ($m in 'Get_Fan', 'Get_Temperature') {
            try { Write-Log ('{0,-15}: {1}' -f $m, (Format-Bajty (Get-Msi $m 0))) } catch { Write-Log "$m BLAD: $($_.Exception.Message)" }
        }
        $nastepnyOdczyt = (Get-Date).AddSeconds(10)
    }
    Start-Sleep -Milliseconds $OdstepMs
}
Write-Log '=== Koniec'
