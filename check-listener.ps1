$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot/Listener.cs"
foreach($ip in @('127.0.0.1','::1')) {
    if ($ip -eq '::1' -and ![Net.Sockets.Socket]::OSSupportsIPv6) {continue}
    $listener = [Net.Sockets.TcpListener]::new([ipaddress]::Parse($ip),0)
    try {
        $listener.Start()
        $ep=$listener.LocalEndpoint
        if (![Listener]::Owns($ep,$PID) -or [Listener]::Owns($ep,0)) {throw "Wrong listener owner for $ep"}
        try { [Listener]::CheckAvailable($ep); throw "Occupied endpoint accepted" }
        catch [Net.Sockets.SocketException] {}
    } finally { $listener.Stop() }
    [Listener]::CheckAvailable($ep)
    if ([Listener]::Owns($ep,$PID)) { throw "Closed endpoint reported active" }
}
'Listener checks passed'
