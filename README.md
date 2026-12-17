# Workstation Pro · IT Toolbox 5.0

A Windows desktop toolkit for workstation checks, repair tickets, device handover and file backups. The interface supports **Türkçe**, **Deutsch** and **English**.

[Download the Windows ZIP](https://raw.githubusercontent.com/Pitcairns/arbeitsplatz-check/v5.0.0/downloads/WorkstationPro-5.0.zip) · [Standalone EXE](https://raw.githubusercontent.com/Pitcairns/arbeitsplatz-check/v5.0.0/downloads/WCP500.exe) · [Release notes and checksums](https://github.com/Pitcairns/arbeitsplatz-check/releases/tag/v5.0.0)

The original [PowerShell checklist](Arbeitsplatz-Check.ps1) remains available. The desktop app runs independently.

## Getting started

1. Download the v5.0 ZIP and extract it to a new folder.
2. Run `WCP500.exe` on Windows 10 or 11 with .NET Framework 4.8. Start with a standard user account. Some checks require administrator rights.
3. Choose your language and select **Full scan**. If the window does not open, run `TANI.cmd` from the extracted folder to see the exit code.

The executable is unsigned. Follow your organization's security policies. Review the [user guide](README.txt) before running maintenance or installation tasks.

| Language | First steps |
| --- | --- |
| Türkçe | ZIP dosyasını ayıkla, `WCP500.exe` dosyasını aç ve **Tam tarama** seçeneğine bas. |
| Deutsch | ZIP entpacken, `WCP500.exe` öffnen und **Vollscan** starten. |

## Features

- Check hardware, installed software, Windows security settings and network connectivity.
- Record repair jobs, costs and warranty dates. Print service forms and QR or Code 39 labels.
- Create setup profiles for WinGet, compare local driver inventories and export reports.
- Copy regular files into a separate directory, verify SHA-256 checksums and restore to a fresh folder.

## Privacy and limitations

Local records and backups are unencrypted. Keep customer data, logs and reports out of Git. The app stores local settings and records under `%LOCALAPPDATA%\WorkstationCheckPro\%COMPUTERNAME%`. A full scan tests connectivity to www.microsoft.com. Optional network tests contact external services as described in the guide.

Backups exclude linked items and filesystem permissions. Check skipped items and verify the backup before relying on it. Health scores and diagnostic findings are estimates. Sensor availability depends on hardware and drivers. Native Windows operations still require validation on target hardware.

## Build from source

On a Windows system with the .NET Framework compiler, run `Source\Build.cmd`. The output is `Source\WCP500.exe`. The QR code component is [QRCoder 1.6.0](https://www.nuget.org/packages/QRCoder/1.6.0), distributed under its [MIT license](Source/License.txt).
