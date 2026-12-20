$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /out:NogonTray.exe NogonTray.cs TrayLog.cs ServerSettings.cs
if ($LASTEXITCODE) { throw "Compilation failed" }
