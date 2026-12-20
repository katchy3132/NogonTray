# NogonTray

A Windows notification area controller for Nogon. Requires Windows with .NET Framework 4.8 and Nogon configured to serve http://127.0.0.1:4433/.

Run `./build.ps1` in PowerShell. Copy NogonTray.exe beside nogon.exe, then launch NogonTray.exe. Right-click the N icon to enable Start with Windows for your account. Double-click to open search. Green means responding, orange means starting, stopping or waiting, and red means stopped.

The tray uses the default Nogon configuration and runs `nogon.exe listen` from the executable directory. It adopts a running instance from that path in the current session. Stop, restart and exit request Ctrl+C for servers launched by the tray. An externally launched server or an unresponsive one requires confirmation before forced termination. Decline if a write is in progress. Exit and stop Nogon leaves the login preference unchanged.

Logs are kept locally in %LOCALAPPDATA%\NogonTray and rotated at 2 MB. Existing external processes retain their original output destinations. Startup uses HKCU\Software\Microsoft\Windows\CurrentVersion\Run. To uninstall, disable Start with Windows, exit, then remove NogonTray.exe.
