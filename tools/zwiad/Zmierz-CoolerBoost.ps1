# Zwiad Cooler Boost (SPEC, czesc 7): TYLKO ODCZYT przez WMI MSI_ACPI, zadnego Set_*.
# Uruchomic jako administrator (WMI MSI_ACPI bez admina: "Odmowa dostepu").
# W trakcie pomiaru w MSI Center wlaczyc Cooler Boost, odczekac ~10 s, wylaczyc.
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

function Format-Hex([byte[]]$b, [int]$ile = 32) {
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
Write-Log ('Get_WMI  : ' + (Format-Hex (Get-Msi 'Get_WMI' $null) 4))
Write-Log ('Get_EC   : ' + (Format-Hex (Get-Msi 'Get_EC' $null)))

$poprzedni = $null
$koniec = (Get-Date).AddSeconds($Sekundy)
while ((Get-Date) -lt $koniec) {
    try {
        $b = Get-Msi 'Get_Data' 0x98
        $stan = '{0} | bajt[1]=0x{1:X2} bit7={2}' -f (Format-Hex $b 4), $b[1], (($b[1] -shr 7) -band 1)
    } catch {
        $stan = 'BLAD: ' + $_.Exception.Message
    }
    if ($stan -ne $poprzedni) { Write-Log "Get_Data(0x98): $stan"; $poprzedni = $stan }
    Start-Sleep -Milliseconds $OdstepMs
}
Write-Log '=== Koniec'
