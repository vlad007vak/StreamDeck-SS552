# Instalator pomocnika Cooler Boost (SPEC czesc 7: D50, D51, D55). Uruchamia Wlad w terminalu administratora, poza Claude.
# Instalacja: dotnet publish -> C:\Program Files\StreamDeckSS552 -> %ProgramData%\StreamDeckSS552 z ACL -> zadania
#             \StreamDeckSS552\Cooler toggle i Cooler stan -> test "Cooler stan" (tylko odczyt EC) -> podsumowanie R7.2.
# -Usun: wyrejestrowuje zadania i usuwa folder programu, folder stanu oraz folder zadan.
# Ponowne uruchomienie = podmiana (nowa wersja pomocnika). Przebieg zapisywany do tools\cooler\instalacja.log.
param(
    [switch]$Usun,
    # Konto zalogowane przy konsoli (Wlad) - zadania maja dzialac na nim, nie na koncie, ktorym podniesiono terminal
    [string]$Uzytkownik = (Get-CimInstance Win32_ComputerSystem).UserName
)
$ErrorActionPreference = 'Stop'

$Program = Join-Path $env:ProgramFiles 'StreamDeckSS552'
$Stan = Join-Path $env:ProgramData 'StreamDeckSS552'
$PlikStanu = Join-Path $Stan 'cooler.json'
$Exe = Join-Path $Program 'ss552-cooler.exe'
$FolderZadan = '\StreamDeckSS552\'
$Zadania = [ordered]@{ 'Cooler toggle' = 'toggle'; 'Cooler stan' = 'stan' } # stale argumenty (D50)
$Repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent

$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) { throw 'Uruchom jako administrator.' }

Start-Transcript -Path (Join-Path $PSScriptRoot 'instalacja.log') -Append | Out-Null
try {
    # Wspolne: zadania i folder zadan
    foreach ($nazwa in $Zadania.Keys) {
        if (Get-ScheduledTask -TaskPath $FolderZadan -TaskName $nazwa -ErrorAction SilentlyContinue) {
            Unregister-ScheduledTask -TaskPath $FolderZadan -TaskName $nazwa -Confirm:$false
            Write-Host "Usunieto zadanie $FolderZadan$nazwa"
        }
    }

    if ($Usun) {
        try {
            $harmonogram = New-Object -ComObject Schedule.Service
            $harmonogram.Connect()
            $harmonogram.GetFolder('\').DeleteFolder('StreamDeckSS552', 0)
            Write-Host "Usunieto folder zadan $FolderZadan"
        } catch { Write-Host "Folder zadan: $($_.Exception.Message)" }
        foreach ($d in $Program, $Stan) {
            if (Test-Path -LiteralPath $d) { [IO.Directory]::Delete($d, $true); Write-Host "Usunieto $d" }
        }
        Write-Host 'Gotowe: pomocnik Cooler Boost odinstalowany.' -ForegroundColor Green
        return
    }

    if (-not $Uzytkownik) { throw 'Nie znaleziono konta przy konsoli - podaj -Uzytkownik KOMPUTER\nazwa.' }
    Write-Host "Konto zadan: $Uzytkownik"

    # 1. Publikacja do folderu tymczasowego
    $tmp = Join-Path ([IO.Path]::GetTempPath()) ('ss552-cooler-' + [guid]::NewGuid().ToString('N'))
    & dotnet publish (Join-Path $Repo 'src\Ss552.Cooler\Ss552.Cooler.csproj') -c Release -o $tmp --nologo
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish: kod $LASTEXITCODE" }
    if (-not (Test-Path -LiteralPath (Join-Path $tmp 'ss552-cooler.exe'))) { throw "brak ss552-cooler.exe w $tmp" }

    # 2. Program Files (ACL dziedziczony: zapis tylko administratorzy); podmiana calej zawartosci
    if (Test-Path -LiteralPath $Program) { [IO.Directory]::Delete($Program, $true) }
    New-Item -ItemType Directory -Path $Program | Out-Null
    Copy-Item -Path (Join-Path $tmp '*') -Destination $Program -Recurse
    [IO.Directory]::Delete($tmp, $true)
    Write-Host "Skopiowano pomocnika do $Program"

    # 3. Folder stanu: nowy, od razu z ACL bez dziedziczenia (D51); SID-y - nazwy grup zaleza od jezyka Windows
    if (Test-Path -LiteralPath $Stan) {
        if ((Get-Item -LiteralPath $Stan -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "$Stan jest dowiazaniem - przerwano" }
        [IO.Directory]::Delete($Stan, $true) # Directory.Delete nie wchodzi w dowiazania wewnatrz
    }
    $acl = New-Object System.Security.AccessControl.DirectorySecurity
    $acl.SetAccessRuleProtection($true, $false)
    $dziedziczenie = [System.Security.AccessControl.InheritanceFlags]'ContainerInherit, ObjectInherit'
    foreach ($wpis in @(
            @('S-1-5-18', 'FullControl'),       # SYSTEM
            @('S-1-5-32-544', 'FullControl'),   # Administratorzy
            @('S-1-5-32-545', 'ReadAndExecute') # Uzytkownicy - tylko odczyt
        )) {
        $sid = New-Object System.Security.Principal.SecurityIdentifier $wpis[0]
        $acl.AddAccessRule((New-Object System.Security.AccessControl.FileSystemAccessRule $sid, $wpis[1], $dziedziczenie, 'None', 'Allow'))
    }
    $acl.SetOwner((New-Object System.Security.Principal.SecurityIdentifier 'S-1-5-32-544'))
    [IO.Directory]::CreateDirectory($Stan, $acl) | Out-Null
    Write-Host "Utworzono $Stan (ACL bez dziedziczenia)"

    # 4. Zadania: konto Wlada, interaktywnie, najwyzsze uprawnienia, bez wyzwalaczy, IgnoreNew, 1 min, takze na baterii
    $principal = New-ScheduledTaskPrincipal -UserId $Uzytkownik -LogonType Interactive -RunLevel Highest
    $ustawienia = New-ScheduledTaskSettingsSet -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Minutes 1) `
        -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
    foreach ($nazwa in $Zadania.Keys) {
        $akcja = New-ScheduledTaskAction -Execute $Exe -Argument $Zadania[$nazwa]
        Register-ScheduledTask -TaskPath $FolderZadan -TaskName $nazwa -Action $akcja -Principal $principal -Settings $ustawienia `
            -Description "SS-552: Cooler Boost ($($Zadania[$nazwa])) - SPEC czesc 7" -Force | Out-Null
        Write-Host "Zarejestrowano $FolderZadan$nazwa"
    }

    # 5. Test: "Cooler stan" (tylko odczyt EC) -> plik stanu
    $start = [DateTime]::UtcNow
    Start-ScheduledTask -TaskPath $FolderZadan -TaskName 'Cooler stan'
    $koniec = (Get-Date).AddSeconds(10)
    while ((Get-Date) -lt $koniec -and -not ((Test-Path -LiteralPath $PlikStanu) -and (Get-Item -LiteralPath $PlikStanu).LastWriteTimeUtc -ge $start)) {
        Start-Sleep -Milliseconds 200
    }
    Write-Host ''
    if (Test-Path -LiteralPath $PlikStanu) { Write-Host "Plik stanu: $(Get-Content -LiteralPath $PlikStanu -Raw)" }
    else { Write-Host 'Plik stanu: BRAK po 10 s' -ForegroundColor Red }
    $info = Get-ScheduledTaskInfo -TaskPath $FolderZadan -TaskName 'Cooler stan'
    Write-Host "Cooler stan: ostatni wynik $($info.LastTaskResult)"

    # 6. Podsumowanie R7.2
    Write-Host ''
    foreach ($nazwa in $Zadania.Keys) {
        $xml = [xml](Export-ScheduledTask -TaskPath $FolderZadan -TaskName $nazwa)
        $t = $xml.Task
        Write-Host ("{0,-14} exe={1} arg={2} RunLevel={3} Logon={4} User={5} Multi={6} Limit={7} Bateria={8} Wyzwalacze={9}" -f $nazwa,
            $t.Actions.Exec.Command, $t.Actions.Exec.Arguments, $t.Principals.Principal.RunLevel, $t.Principals.Principal.LogonType,
            $t.Principals.Principal.UserId, $t.Settings.MultipleInstancesPolicy, $t.Settings.ExecutionTimeLimit,
            $(if ($t.Settings.DisallowStartIfOnBatteries -eq 'false') { 'tak' } else { 'NIE' }),
            $(if ($t.Triggers -and $t.Triggers.HasChildNodes) { 'SA' } else { 'brak' }))
    }
    Write-Host ''
    & icacls $Stan
    Write-Host 'Gotowe: pomocnik Cooler Boost zainstalowany.' -ForegroundColor Green
}
finally {
    Stop-Transcript | Out-Null
}
