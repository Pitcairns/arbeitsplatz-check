@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /target:winexe /platform:anycpu /optimize+ /win32icon:Pro.ico /out:WCP500.exe /reference:System.Drawing.dll,System.Windows.Forms.dll,System.Management.dll,System.IO.Compression.dll,Microsoft.CSharp.dll -r:QRCoder.dll Main.cs Scan.cs Tools.cs Shell.cs Devices.cs Work.cs Embed.cs Hub.cs Files.cs Jobs.cs Metrics.cs
