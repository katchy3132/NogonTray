$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $PSScriptRoot ServerSettings.cs)
$defaults=[ServerSettings]::new([ServerSettings]::Defaults.Split([char]10))
if ($defaults.Address -ne '127.0.0.1:4433') {throw 'Unexpected default'}
foreach ($case in @(
    @('127.0.0.1','9000','127.0.0.1:9000','http://127.0.0.1:9000/'),
    @('192.168.1.25','1','192.168.1.25:1','http://192.168.1.25:1/'),
    @('::1','65535','[::1]:65535','http://[::1]:65535/'),
    @('0.0.0.0','8080','0.0.0.0:8080','http://127.0.0.1:8080/'),
    @('::','8080','[::]:8080','http://[::1]:8080/')
)) {
    $settings=[ServerSettings]::new([string[]]@("IP=$($case[0])","Port=$($case[1])"))
    if ($settings.Address -ne $case[2] -or $settings.Url -ne $case[3]) {throw "Wrong endpoint $case"}
}
foreach ($bad in 'Port=1','IP=127.0.0.1','IP=host;Port=1','IP=127.0.0.1;Port=0','IP=::1;Port=65536','IP=::1;Port=1;Port=2','IP=::1;Port=1 --public') {
    try { $null=[ServerSettings]::new($bad.Split(';')) } catch [FormatException] {continue}
    throw "Accepted $bad"
}
'Server settings checks passed'
