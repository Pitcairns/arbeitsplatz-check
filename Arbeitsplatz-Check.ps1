<#
.SYNOPSIS
    Prüft einen Windows-Arbeitsplatz vor der Übergabe an neue Mitarbeitende und erstellt einen Bericht.

.DESCRIPTION
    Sammelt System-, Netzwerk- und Softwareinformationen, prüft ob die Standardsoftware installiert ist,
    und speichert einen Textbericht. Das Skript ändert am System nichts, außer dem Bericht
    und – nur mit -OrdnerAnlegen – den Standardordnern im Benutzerprofil.

.PARAMETER Pflichtsoftware
    Namen (oder Namensteile) der Programme, die installiert sein müssen.

.PARAMETER BerichtOrdner
    Wohin der Bericht geschrieben wird. Standard: Desktop des aktuellen Benutzers.

.PARAMETER OrdnerAnlegen
    Legt die Standardordner (z. B. Projekte, Scans) im Benutzerprofil an, falls sie fehlen.

.EXAMPLE
    .\Arbeitsplatz-Check.ps1
    .\Arbeitsplatz-Check.ps1 -Pflichtsoftware "Microsoft Office","Google Chrome","7-Zip" -OrdnerAnlegen
#>
[CmdletBinding()]
param(
    [string[]]$Pflichtsoftware = @('Microsoft 365', 'Google Chrome', '7-Zip', 'Adobe Acrobat'),
    [string]$BerichtOrdner = [Environment]::GetFolderPath('Desktop'),
    [switch]$OrdnerAnlegen,
    [string[]]$Standardordner = @('Projekte', 'Scans', 'Vorlagen'),
    [int]$MinFreierSpeicherGB = 20
)

$ergebnisse = New-Object System.Collections.Generic.List[object]
function Add-Pruefung([string]$Bereich, [string]$Punkt, [bool]$Ok, [string]$Wert) {
    $ergebnisse.Add([pscustomobject]@{ Bereich = $Bereich; Punkt = $Punkt; Status = $(if ($Ok) { 'OK' } else { 'FEHLER' }); Wert = $Wert })
}

# --- System ---
$os  = Get-CimInstance Win32_OperatingSystem
$cs  = Get-CimInstance Win32_ComputerSystem
$cpu = Get-CimInstance Win32_Processor | Select-Object -First 1
$ramGB = [math]::Round($cs.TotalPhysicalMemory / 1GB, 1)
$laufzeit = (Get-Date) - $os.LastBootUpTime

Add-Pruefung 'System' 'Computername'  $true "$env:COMPUTERNAME"
Add-Pruefung 'System' 'Benutzer'      $true "$env:USERDOMAIN\$env:USERNAME"
Add-Pruefung 'System' 'Betriebssystem' $true "$($os.Caption) (Build $($os.BuildNumber))"
Add-Pruefung 'System' 'CPU'           $true $cpu.Name.Trim()
Add-Pruefung 'System' 'Arbeitsspeicher' ($ramGB -ge 8) "$ramGB GB (Minimum 8 GB)"
Add-Pruefung 'System' 'Laufzeit seit Neustart' ($laufzeit.TotalDays -lt 14) ("{0:N0} Tage" -f $laufzeit.TotalDays)

# --- Speicher ---
Get-CimInstance Win32_LogicalDisk -Filter 'DriveType=3' | ForEach-Object {
    $freiGB = [math]::Round($_.FreeSpace / 1GB, 1)
    Add-Pruefung 'Speicher' "Laufwerk $($_.DeviceID)" ($freiGB -ge $MinFreierSpeicherGB) "$freiGB GB frei (Minimum $MinFreierSpeicherGB GB)"
}

# --- Netzwerk ---
$ipConfig = Get-NetIPConfiguration | Where-Object { $_.IPv4DefaultGateway -and $_.NetAdapter.Status -eq 'Up' }
if ($ipConfig) {
    foreach ($nic in $ipConfig) {
        Add-Pruefung 'Netzwerk' "Adapter $($nic.InterfaceAlias)" $true ("IP {0}, Gateway {1}, DNS {2}" -f $nic.IPv4Address.IPAddress, $nic.IPv4DefaultGateway.NextHop, ($nic.DNSServer.ServerAddresses -join ', '))
    }
} else {
    Add-Pruefung 'Netzwerk' 'Aktiver Adapter' $false 'Kein Adapter mit Gateway gefunden'
}
$internet = Test-NetConnection -ComputerName 'www.microsoft.com' -Port 443 -InformationLevel Quiet -WarningAction SilentlyContinue
Add-Pruefung 'Netzwerk' 'Internet (HTTPS)' $internet $(if ($internet) { 'erreichbar' } else { 'nicht erreichbar' })

# --- Software ---
$uninstallKeys = @(
    'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*',
    'HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*',
    'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*'
)
$installiert = Get-ItemProperty $uninstallKeys -ErrorAction SilentlyContinue |
    Where-Object DisplayName | Select-Object -ExpandProperty DisplayName -Unique
foreach ($app in $Pflichtsoftware) {
    $treffer = $installiert | Where-Object { $_ -like "*$app*" } | Select-Object -First 1
    Add-Pruefung 'Software' $app ([bool]$treffer) $(if ($treffer) { $treffer } else { 'nicht installiert' })
}

# --- Updates & Sicherheit ---
$letztesUpdate = Get-HotFix | Where-Object InstalledOn | Sort-Object InstalledOn -Descending | Select-Object -First 1
if ($letztesUpdate) {
    $alterTage = ((Get-Date) - $letztesUpdate.InstalledOn).Days
    Add-Pruefung 'Sicherheit' 'Letztes Windows-Update' ($alterTage -le 30) ("{0} ({1:d}, vor {2} Tagen)" -f $letztesUpdate.HotFixID, $letztesUpdate.InstalledOn, $alterTage)
} else {
    Add-Pruefung 'Sicherheit' 'Letztes Windows-Update' $false 'kein Update gefunden'
}
$defender = Get-MpComputerStatus -ErrorAction SilentlyContinue
if ($defender) {
    Add-Pruefung 'Sicherheit' 'Microsoft Defender' ($defender.AntivirusEnabled -and $defender.RealTimeProtectionEnabled) ("Echtzeitschutz: {0}, Signaturen vom {1:d}" -f $defender.RealTimeProtectionEnabled, $defender.AntivirusSignatureLastUpdated)
}
$bitlocker = Get-BitLockerVolume -MountPoint $env:SystemDrive -ErrorAction SilentlyContinue
if ($bitlocker) {
    Add-Pruefung 'Sicherheit' "BitLocker $env:SystemDrive" ($bitlocker.ProtectionStatus -eq 'On') "$($bitlocker.ProtectionStatus)"
}

# --- Standardordner (nur mit -OrdnerAnlegen) ---
if ($OrdnerAnlegen) {
    foreach ($name in $Standardordner) {
        $pfad = Join-Path $env:USERPROFILE $name
        if (-not (Test-Path $pfad)) { New-Item -ItemType Directory -Path $pfad | Out-Null }
        Add-Pruefung 'Ordner' $name (Test-Path $pfad) $pfad
    }
}

# --- Bericht ---
$fehler = @($ergebnisse | Where-Object Status -eq 'FEHLER')
$datei = Join-Path $BerichtOrdner ("Arbeitsplatz-Bericht_{0}_{1:yyyy-MM-dd_HHmm}.txt" -f $env:COMPUTERNAME, (Get-Date))
$kopf = "Arbeitsplatz-Check $env:COMPUTERNAME – $(Get-Date -Format 'dd.MM.yyyy HH:mm')`r`nErgebnis: $($ergebnisse.Count - $fehler.Count) OK, $($fehler.Count) FEHLER`r`n"
$kopf + ($ergebnisse | Format-Table -AutoSize -Wrap | Out-String -Width 200) | Set-Content -Path $datei -Encoding UTF8

$ergebnisse | Format-Table -AutoSize
Write-Host "Bericht gespeichert: $datei"
if ($fehler.Count -gt 0) {
    Write-Warning "$($fehler.Count) Prüfung(en) fehlgeschlagen – siehe Bericht."
    exit 1
}
exit 0
