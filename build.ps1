$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /resource:docs\nogon.png,nogon.png /out:NogonTray.exe NogonTray.cs TrayLog.cs ServerSettings.cs Listener.cs Recovery.cs NogonService.cs
if ($LASTEXITCODE) { throw "Compilation failed" }
