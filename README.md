# NogonTray

Control [Nogon](https://github.com/asciimoo/nogon) from the Windows notification area. Double-click the **N** to open search, or right-click to manage the server without keeping a terminal open.

![NogonTray menu showing a running server, Stop, Restart, logs, configuration and startup options](docs/tray.png)

> **Preview** — Live Stop and Restart testing is incomplete. No production build has been approved. See [release checks](#release-checks) before publishing.

## Getting started

1. Install Nogon separately and verify that it serves search at [127.0.0.1:4433](http://127.0.0.1:4433/). This is the default address. See Server settings to change it.
2. Place a reviewed build of `NogonTray.exe` beside `nogon.exe`. Launch the tray app once. It starts the server or connects to an existing process at that path in your session.
3. Look for the **N** in the taskbar overflow menu. Right-click and select **Start with Windows** to launch it whenever you sign in.

## Using the menu

| Icon | Meaning |
| --- | --- |
| Green | The process is running and the web interface responds. |
| Orange | The server is starting, stopping or waiting for a response. |
| Red | No matching process was found. |

**Stop** leaves the tray app open. **Restart** stops the current process and starts another. **Exit and stop Nogon** closes both and preserves your sign-in preference.

The tray requests Ctrl+C from a server it launched. If it cannot shut down gracefully, including when you started Nogon elsewhere, it asks before forcing termination. Decline if writes may be in progress.

**View logs** opens `%LOCALAPPDATA%\NogonTray\tray.log`. The tray keeps one previous log in `tray.log.old`. Servers launched elsewhere retain their original output destination. **Nogon configuration** opens `%LOCALAPPDATA%\nogon\config.yml`.

To uninstall, disable **Start with Windows**, exit the tray and remove only `NogonTray.exe`. The login preference uses the current user's Windows Run key.

## Server settings (pending review)

Choose **NogonTray configuration** to edit `%LOCALAPPDATA%\NogonTray\NogonTray.ini`. This single file holds both the server and log settings shown below. Save address changes and choose **Restart**. The tray validates the settings before stopping the running server.

```ini
IP=127.0.0.1
Port=4433
```

Use a local IPv4 or IPv6 address without brackets and a port from 1 to 65535. Loopback keeps the server local. The tray passes the address to Nogon with `--address` and uses it for the browser and health checks. For wildcard binds, the browser and checks use loopback. The tray never adds `--public`. Nogon may refuse a non-loopback address depending on its access settings.

This overrides the address only for tray launches. Match the settings to your existing server if you launch it separately. Update any browser extensions or clients that still use the old URL.

## Log settings (pending review)

Open **NogonTray configuration** to edit `%LOCALAPPDATA%\NogonTray\NogonTray.ini`. The next log entry picks up saved changes.

```ini
MaxSizeMB=2
MaxAgeHours=0
```

Use whole numbers. Zero disables a limit. One MB is 1,000,000 bytes. Set MaxAgeHours to 24 for daily rotation. The next entry starts a new file if it would exceed the size limit or if the current file has reached the age limit. A single long entry stays intact. Invalid settings or two zeroes keep the last valid limits, or the defaults at startup.

## Build from source

On Windows with .NET Framework 4.8, run `./build.ps1` in PowerShell from the repository root. It compiles `NogonTray.cs`, `ServerSettings.cs` and `TrayLog.cs`. No separate test executables are needed.

## Release checks

During development, Bitdefender quarantined two local test harnesses and flagged a PowerShell process. The harnesses are excluded from the repository and build. The incident remains unresolved.

Before publishing, review the incident and source, scan the release artifact, and verify the following on a clean Windows installation.

- Starting twice leaves one tray and one server.
- Stop closes the listener. Start restores search. Restart replaces the server PID and restores search without force.
- An externally launched server is handled safely. Declining force leaves it running.
- Sign-in startup, logs, configuration and exit all work.

Maintainers can run **Actions → Draft release** on main with a new version such as `v0.1.0`. The workflow builds the selected commit and attaches an unsigned executable and SHA-256 checksum to a draft. Review the results and write release notes before publishing. The workflow never publishes automatically.

## Background operation

The tray starts Nogon without a visible console and captures its output in the tray log. Windows may still show a console host process in Task Manager. If you start Nogon separately, the tray leaves that terminal unchanged.

For maintenance, run `NogonTray.exe --stop-server` beside Nogon. This requests Ctrl+C only if the server has a private console. It leaves the tray open, never forces termination, and returns exit code 1 if a clean stop cannot be confirmed.
