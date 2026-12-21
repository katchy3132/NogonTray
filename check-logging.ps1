$ErrorActionPreference = 'Stop'
Add-Type -Path @("$PSScriptRoot/ServerSettings.cs","$PSScriptRoot/TrayLog.cs")
$folder = Join-Path $PSScriptRoot ('bin/logcheck-' + [guid]::NewGuid())
$configDir = New-Item -ItemType Directory -Path (Join-Path $folder 'Nogon') -Force
$log = [TrayLog]::new($folder,$configDir.FullName)
if ($log.Settings -ne (Join-Path $configDir.FullName 'NogonTray.ini')) { throw 'Settings location' }
$file = Join-Path $folder tray.log
$log.Write('first')
if (!(Test-Path $log.Settings) -or (Test-Path "$file.old")) { throw 'Defaults' }
function Set-TestLimits([int]$mb,[int]$hours) {
    Start-Sleep -Milliseconds 40
    Set-Content -LiteralPath $log.Settings -Value "IP=127.0.0.1`nPort=8877`nMaxSizeMB=$mb`nMaxAgeHours=$hours"
}
Set-TestLimits 1 0
if ([ServerSettings]::Read($log.Settings).Address -ne '127.0.0.1:8877') { throw 'Combined settings' }
$log.Write('x' * 960)
if (Test-Path "$file.old") { throw 'Rotated at KB instead of MB' }
$log.Write('x' * 999960)
if ((Get-Content "$file.old" -Raw) -notmatch 'first') { throw 'Size rotation' }
Set-TestLimits 0 5
[IO.File]::SetCreationTimeUtc($file,[datetime]::UtcNow.AddHours(-4))
$log.Write('second')
if ((Get-Content $file -Raw) -notmatch 'xxx') { throw 'Size disable' }
[IO.File]::SetCreationTimeUtc($file,[datetime]::UtcNow.AddHours(-6))
$log.Write('third')
$log.Write('fourth')
if ((Get-Content "$file.old" -Raw) -notmatch 'second' -or (Get-Content $file -Raw) -notmatch 'third') { throw 'Age rotation' }
Set-TestLimits 0 0
[IO.File]::SetCreationTimeUtc($file,[datetime]::UtcNow.AddHours(-6))
$log.Write('fifth')
if ((Get-Content "$file.old" -Raw) -notmatch 'fourth') { throw 'Invalid limits' }
if (!$log.Warning) { throw 'Missing invalid limits warning' }
Set-TestLimits 2 24
$log.Write('recovered')
if ($log.Warning) { throw 'Warning did not clear' }
'Log rotation checks passed'
