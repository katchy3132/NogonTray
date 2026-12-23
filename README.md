<p align="center">
  <a href="https://github.com/asciimoo/nogon"><img src="docs/nogon.png" alt="Nogon" width="88"></a>
</p>
<h1 align="center">NogonTray</h1>
<p align="center">Run Nogon in the Windows notification area without keeping a terminal open.</p>
<p align="center"><a href="https://github.com/katchy3132/NogonTray/releases/latest/download/NogonTray.exe">Download for Windows</a> · <a href="#installation">Installation</a> · <a href="#settings">Settings</a> · <a href="#build-and-test">Build and test</a> · <a href="https://nogon.eu/docs">Nogon docs</a></p>

<img align="right" src="docs/tray.png" width="208" alt="NogonTray menu with server controls, separate configuration files and Start with Windows enabled">

NogonTray is an independent Windows companion for [Nogon](https://github.com/asciimoo/nogon), a personal search engine for your web history and files.

<img src="docs/tray-icon.png" alt="NogonTray running with a green badge" align="middle"> **Double-click the tray icon** to open search in your browser. Right-click to start, stop or restart the server, view logs, edit settings or start Nogon when you sign in.

| Status badge | Meaning |
| --- | --- |
| 🟢 Green | Nogon owns the configured listener and its web interface responds. |
| 🟠 Orange | Starting, stopping or waiting for a response. |
| 🔴 Red | No matching Nogon process was found. |

<br clear="right">

## Installation

**Windows · .NET Framework 4.8 · No compiler required for release builds**

**Install NogonTray in the same folder as `nogon.exe`.** You only need to add `NogonTray.exe`. On first launch it creates `NogonTray.ini` beside `tray.log` in `%LOCALAPPDATA%\NogonTray`.

1. Find the folder containing `nogon.exe`. If Nogon is already running, stop it before switching to the tray. For a new installation, download [Nogon for Windows](https://github.com/asciimoo/nogon/releases), name the executable `nogon.exe`, and put it in `%LOCALAPPDATA%\Programs\Nogon`. Choose a folder other standard users cannot modify.
2. Download **NogonTray.exe** from the **Assets** section of the [latest release](https://github.com/katchy3132/NogonTray/releases/latest) and place it alongside `nogon.exe`. The source archives are for [building from source](#build-and-test).
3. Run **NogonTray.exe** as your regular Windows user. Double-click the Nogon logo in the notification area to open [local search](http://127.0.0.1:4433/).
4. To start automatically at sign-in, right-click the logo and select **Start with Windows**.

After first launch, a typical installation looks like this.

```text
Nogon/
    nogon.exe
    NogonTray.exe
```

To verify a release, compare the result of `Get-FileHash .\NogonTray.exe` in PowerShell with the published `SHA256SUMS.txt`.

### Updating

Choose **Exit and stop Nogon**, replace only `NogonTray.exe` with the new release and launch it again. Your settings stay in place.

**Stop** leaves the tray open. **Exit and stop Nogon** closes both and keeps your sign-in preference. If you launched Nogon separately, stop it in its original terminal. Decline any force-stop prompt while indexing or writing data.

## Windows service (Nogon 0.23+)

Use this option to run Nogon at boot, even before anyone signs in. For the [Windows service](https://github.com/asciimoo/nogon/releases/tag/v0.23.0), choose a permanent, administrator-controlled installation folder such as `Program Files\Nogon`. The account `NT SERVICE\Nogon` needs read access to the program and configuration, and Modify access to the data directory. Check these permissions if you already have data or installed under your user profile. The tray leaves permissions unchanged.

1. Set the listening address in Nogon's configuration. Match the IP and port in NogonTray.ini so the tray can check the service and open search.
2. Select **Stop**, then **Install as Windows service**. Approve the administrator prompt with your own account. Nogon installs and starts the service.
3. Use **Start**, **Stop** and **Restart** to control the service. **Exit NogonTray** leaves it running. **Start with Windows** launches the tray at sign-in.

Windows manages the service lifecycle. Tray recovery and the command-line address override apply only to desktop servers. If the badge stays orange, check `nogon service status`, the address and account permissions. The tray controls only services registered by Nogon using the adjacent executable.

**Uninstall Windows service** stops the service and keeps your configuration and index. Select **Start** to resume desktop mode.

## Server recovery

If a server launched by NogonTray exits unexpectedly, the tray logs the PID, exit code and uptime. It schedules up to three retries after 5, 15 and 60 seconds. The health check runs every three seconds, so a retry may start slightly later. Five healthy minutes reset the retry count.

Choose **Stop** to cancel a pending restart. Intentional stops and Windows session shutdown suppress automatic recovery. If the tray itself closes, launch it again or use **Start with Windows** at your next sign-in.

## Settings

| Tray command | File | Purpose |
| --- | --- | --- |
| Nogon configuration | `%LOCALAPPDATA%\nogon\config.yml` | Nogon's own settings |
| NogonTray configuration | `%LOCALAPPDATA%\NogonTray\NogonTray.ini` | Server address and log rotation |
| View logs | `%LOCALAPPDATA%\NogonTray\tray.log` | Tray events and output from servers the tray launches |

### NogonTray.ini defaults

```ini
IP=127.0.0.1
Port=4433
MaxSizeMB=2
MaxAgeHours=0
```

**Server address** · Keep `127.0.0.1` for local use. After changing the IP or port, select **Restart**.

**Log rotation** · Changes apply on the next log entry. Set `MaxSizeMB=40` and `MaxAgeHours=24` to rotate every 40 MB or 24 hours, whichever comes first. Set one limit to `0` to disable it. NogonTray keeps one backup, `tray.log.old`.

## Build and test

From the repository root on Windows, run these commands in PowerShell. The build uses the 64-bit .NET Framework compiler. Each test runs in its own PowerShell 7 process.

```powershell
.\build.ps1
pwsh -NoProfile -File .\check-server.ps1
pwsh -NoProfile -File .\check-logging.ps1
pwsh -NoProfile -File .\check-listener.ps1
pwsh -NoProfile -File .\check-recovery.ps1
pwsh -NoProfile -File .\check-service.ps1
```

The output is `NogonTray.exe`. The checks cover address parsing, log rotation, listener ownership, recovery and service detection. For a manual check, start the tray twice, confirm only one server is running, then verify that **Stop** closes the listener. Choose **Start**, then **Restart**, and verify that search responds under a new server process.

## Maintenance

- **Stop a desktop server from the command line** with `.\NogonTray.exe --stop-server`. This requests Ctrl+C on a private console and leaves the tray open. Exit code 1 means a graceful stop could not be confirmed.
- **Uninstall** by clearing **Start with Windows**, choosing **Exit and stop Nogon** (or **Exit NogonTray** in service mode), and removing `NogonTray.exe`. Your Nogon data stays in place.
- **Prepare a release** from **Actions → Draft release** on `main`. Enter a new tag such as `v0.1.0`. The workflow runs the five automated checks and builds an unsigned executable and SHA-256 checksum. Complete the manual checks before publishing the draft.

## Security

See the [security policy](SECURITY.md) for reporting instructions and safe installation practices.

## License

NogonTray is licensed under the [GNU Affero General Public License, version 3 only](LICENSE) (AGPL-3.0-only). The Nogon logo retains its upstream license and attribution.

## Credits

Most of the code in NogonTray was generated by [OpenAI Codex](https://openai.com/codex/).

The [Nogon logo](https://github.com/asciimoo/nogon/blob/7f02b83065336a44d02ac00b5c42debff5eba163/webui/app/static/logo.png) belongs to the upstream [Nogon project](https://github.com/asciimoo/nogon). NogonTray is independently maintained.
