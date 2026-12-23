$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot/NogonService.cs"
$exe='C:\Program Files\Nogon\nogon.exe'
$description='Nogon search server. Managed by nogon service install.'
$command='"'+$exe+'" service run F:\nogon "C:\Program Files\Nogon"'
$running=[NogonService]::new($exe,$command,$description,4,42)
if (!$running.Managed -or !$running.Running -or $running.Stopped -or $running.Pid -ne 42) {throw 'Running service'}
$stopped=[NogonService]::new($exe,$command,$description,1,0)
if (!$stopped.Managed -or !$stopped.Stopped -or $stopped.Running) {throw 'Stopped service'}
foreach ($other in @('C:\other\nogon.exe service run a b', $exe+'x service run a b', '"'+$exe+'" listen')) {
    if ([NogonService]::new($exe,$other,$description,4,42).Managed) {throw 'Unrelated service'}
}
if ([NogonService]::new($exe,$command,'Other',4,42).Managed) {throw 'Unexpected service description'}
'Service checks passed'
