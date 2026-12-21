# Security policy

## Report a vulnerability

Please keep security details private until maintainers have reviewed them.

- If the [Security tab](https://github.com/katchy3132/NogonTray/security) offers **Report a vulnerability**, use that form.
- While this repository is private, collaborators can contact [the repository owner](https://github.com/katchy3132) through their existing private channel. If you have no private contact, open a minimal issue asking for a secure contact method. Leave out technical details and attachments.

Include the NogonTray release or commit, Windows and Nogon versions, what you expected, what happened, and the potential impact. Provide minimal reproduction steps using synthetic data. Remove personal URLs, search terms, account names and credentials. Avoid sharing entire logs, configuration files or search indexes.

## Scope

NogonTray runs as the signed-in Windows user. Reports about the tray application, startup registration, settings, log handling, build scripts and GitHub release workflow are welcome. Include the affected version even if you cannot reproduce the issue on the latest build.

Report problems confined to the [Nogon server](https://github.com/asciimoo/nogon/security) to its maintainers. If the tray changes how the server is exposed or controlled, please report that interaction here too.

## Security expectations

- Install both executables in a directory that other standard users cannot modify. Startup should run the intended executable under the current account without elevation.
- The default server address stays on loopback. Address settings must not introduce extra command arguments or silently enable public access.
- Status and shutdown decisions must distinguish the intended server from unrelated listeners and command-line processes. Never broadcast a stop signal to a shared terminal.
- Treat logs and settings as private user data. Review reports involving unauthorized access, data loss, unintended network exposure or a change in who can run code with the user's privileges.
- Release artifacts should correspond to reviewed source and pass the automated checks. A checksum alone does not authenticate a publisher.

Maintainers should assess impact based on the permissions required, the affected users and data, and whether the issue occurs under default settings. No response deadline or support window is currently guaranteed.
