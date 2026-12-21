<p align="center">
  <a href="https://github.com/asciimoo/nogon"><img src="docs/nogon.png" alt="Nogon" width="88"></a>
</p>
<h1 align="center">NogonTray</h1>
<p align="center">Run Nogon in the Windows notification area without keeping a terminal open.</p>
<p align="center"><a href="#installation">Installation</a> · <a href="#settings">Settings</a> · <a href="#build-and-test">Build and test</a> · <a href="https://nogon.eu/docs">Nogon docs</a></p>

<img align="right" src="docs/tray.png" width="208" alt="NogonTray menu with server controls, separate configuration files and Start with Windows enabled">

NogonTray is an independent Windows companion for [Nogon](https://github.com/asciimoo/nogon), a personal search engine for your web history and files.

**Double-click the Nogon logo** to open search in your browser. Right-click to start, stop or restart the server, view logs, edit settings or start Nogon when you sign in.

| Status badge | Meaning |
| --- | --- |
| 🟢 Green | Nogon owns the configured listener and its web interface responds. |
| 🟠 Orange | Starting, stopping or waiting for a response. |
| 🔴 Red | No matching Nogon process was found. |

<br clear="right">

## Installation

**Windows · .NET Framework 4.8 · No compiler required for release builds**

1. Download **NogonTray.exe** from the **Assets** section of [NogonTray releases](https://github.com/katchy3132/NogonTray/releases). GitHub's source archives contain code only. If no build is published yet, use the [build instructions](#build-and-test).
2. Download the Windows executable from [Nogon releases](https://github.com/asciimoo/nogon/releases) and name it `nogon.exe`. If you already run Nogon, stop it before switching to the tray.
3. Press **Win + R**, enter `%LOCALAPPDATA%\Programs`, and create a folder named `NogonTray`. Put both files there. Use a folder other standard users cannot modify.
4. Run **NogonTray.exe** as your regular Windows user. Look for the Nogon logo in the notification area or the hidden icons menu. Double-click it to open [local search](http://127.0.0.1:4433/).
5. To launch automatically at sign-in, right-click the logo and select **Start with Windows**.

To verify a release, compare the result of `Get-FileHash .\NogonTray.exe` in PowerShell with the published `SHA256SUMS.txt`.

### Updating

Choose **Exit and stop Nogon**, replace only `NogonTray.exe` with the new release and launch it again. Your settings and search data stay in place. If moving folders, turn **Start with Windows** off before the move and back on afterward.

**Stop** leaves the tray open. **Exit and stop Nogon** closes both and keeps your sign-in preference. If you launched Nogon separately, stop it in its original terminal. Decline any force-stop prompt while indexing or writing data.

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

**Address changes** take effect when you select **Restart**. Use an IPv4 or unbracketed IPv6 address assigned to this PC and a port from 1 to 65535. Keep the loopback default for local use. The tray passes `--address` to Nogon and never adds `--public`. Update any browser extensions or clients that use the previous address.

**Log changes** take effect on the next entry. Use whole numbers. Zero disables one limit. Keep at least one limit enabled. For example, set `MaxSizeMB=40` and `MaxAgeHours=24` to rotate at 40 MB or one day, whichever comes first.

The tray checks the limits before writing each entry and keeps one previous file, `tray.log.old`. One MB equals 1,000,000 bytes. A single long entry stays intact. Review logs for private URLs before sharing them.

## Build and test

From the repository root on Windows, run these commands in PowerShell. The build uses the 64-bit .NET Framework compiler. Each test runs in its own PowerShell 7 process.

```powershell
.\build.ps1
pwsh -NoProfile -File .\check-server.ps1
pwsh -NoProfile -File .\check-logging.ps1
pwsh -NoProfile -File .\check-listener.ps1
```

The output is `NogonTray.exe`. The checks cover address parsing, log rotation and listener ownership. For a manual check, start the tray twice, confirm only one server is running, then verify that **Stop** closes the listener. Choose **Start**, then **Restart**, and verify that search responds under a new server process.

## Maintenance

- **Stop from the command line** with `.\NogonTray.exe --stop-server`. This requests Ctrl+C on a private console and leaves the tray open. Exit code 1 means a graceful stop could not be confirmed.
- **Uninstall** by clearing **Start with Windows**, choosing **Exit and stop Nogon**, and removing `NogonTray.exe`. Your Nogon data stays in place.
- **Prepare a release** from **Actions → Draft release** on `main`. Enter a new tag such as `v0.1.0`. The workflow runs the three automated checks and builds an unsigned executable and SHA-256 checksum. Complete the manual checks before publishing the draft.

## Credits

Most of the code in NogonTray was generated by [OpenAI Codex](https://openai.com/codex/).

The [Nogon logo](https://github.com/asciimoo/nogon/blob/7f02b83065336a44d02ac00b5c42debff5eba163/webui/app/static/logo.png) belongs to the upstream [Nogon project](https://github.com/asciimoo/nogon). NogonTray is independently maintained.
