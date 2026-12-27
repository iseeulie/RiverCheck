# RiverCheck

[Русский](README.md) · [Releases](https://github.com/iseeulie/RiverCheck/releases) · [Report a detection issue](https://github.com/iseeulie/RiverCheck/issues/new?template=detection.yml)

RiverCheck helps poker players review running apps and open browser tabs before a session. It looks for solvers, training tools, AI assistants, scripts and other tools on your Windows computer. It explains its findings and leaves every decision to you.

**1.0.0-rc.1** is a pre-release for Windows 10 and 11 x64 with .NET Framework 4.8. The executable is unsigned. The release includes SHA-256 checksums.

![Dark theme with example processes and an explanation](docs/preview-dark.png)

## Before you play

1. Download `RiverCheck-1.0.0-rc.1-win-x64.zip` from the [release](https://github.com/iseeulie/RiverCheck/releases/tag/v1.0.0-rc.1), extract it and start `RiverCheck.exe` as a standard user before opening a poker client. No installation required.
2. Select a row in **Apps** for an explanation, process names, available publisher information, modules and related processes. **Processes** lists separate records, including background and system processes. Search by name or PID. **Flagged** shows red and orange results.
3. Under **Tabs**, use **Check tab titles** or import a report from the extension. For example, “Zeno – study” identifies Zeno Solver. “Zeno” alone is ambiguous.
4. Save your work and manually close apps you no longer need. Click **Refresh** for a new snapshot. Auto refresh checks processes every 15 seconds while the window is not minimized. **Changes** shows which apps appeared, disappeared or restarted between snapshots. Check tabs again separately.
5. **Exit RiverCheck** and close the extension popup before you play. The app installs no background service, startup entry or tray icon. The extension stays installed until you remove it. It runs no background scans.

## Reading the results

| Label | Suggested action |
| --- | --- |
| 🔴 Close | Save your work and quit the recognized poker tool before playing. |
| 🟠 Review | Check what the program does. It might involve AI, Python, macros, screen capture, remote access or an indirect match. |
| 🟡 Unknown | There is too little evidence. Review the publisher and purpose. Leave unfamiliar system processes running. |
| 🟢 Keep | No immediate action suggested. Review settings such as screen sharing, macros or network access when relevant. |

RiverCheck evaluates running software without room profiles. Check the current rules of your poker site. No label guarantees compliance or protection from account restrictions. When a known poker client is detected, the app skips module inspection, clears tab results and asks you to exit. Some clients may go undetected.

## Two ways to check tabs

- **Desktop check** uses Windows UI Automation to request available tab titles on demand. Private windows may be included. Minimized or inaccessible windows may be incomplete. Limits include 16 windows, 500 tabs and about six seconds of waiting. Some URL-shaped titles are reduced to a known service name. Other addresses are discarded.
- **[RiverCheck Tabs](extension/README.md)** checks domains and titles in ordinary windows of the current browser profile. The full ZIP contains the `extension` folder for Chrome, Edge, Brave and Firefox. The Firefox developer installation is temporary. Run it separately in other profiles. Importing a local JSON summary replaces previous results. Export again after changes.
- If the browser is slow or unresponsive, stop using the title check and review tabs manually or via the extension.

## Accuracy and privacy

- Rules use names, product descriptions, locations, selected modules and available parent–child links. Windows verifies embedded signatures using its local cache. A verified publisher is distinct from the company named in file metadata. A small naive Bayes classifier uses examples bundled with the source for unfamiliar names. It does not learn from your activity. False positives and missed detections are possible.
- Protected processes, system services and other user accounts often expose limited information. The app cannot tell whether a script is analyzing hands. It does not read page contents, messages, browsing history or passwords. A network adapter alone cannot confirm VPN routing.
- **Report** offers a counts-only summary. An optional full report contains app names, process IDs and changes. Desktop reports omit tabs and file paths. The separate extension JSON contains recognized service names and counts. Keep personal reports out of public issues.
- `%LOCALAPPDATA%\RiverCheck` may contain language and theme (`appearance.txt`), personal reminders (`marks.txt`), an updated catalog (`catalog.tsv`) and an optional list of additional executables (`review.txt`, one absolute path per line). Snapshot history stays in memory.
- No telemetry. Settings include Russian and English, light and dark themes and [manual catalog updates](docs/updates.md). A manual GitHub check requests a data file without sending app or tab lists. Download new executables and extension versions separately. Release and feedback links open GitHub in your browser.

## Build from source

Run these commands from the repository root on Windows x64 with the .NET Framework 4.8 compiler and WPF. Extension tests use Node.js 18 or newer.

```powershell
.\build.cmd
.\test.cmd
node extension/test.mjs
.\scripts\Package.ps1 -Version 1.0.0-rc.1
```

The executable goes to `bin` and release archives to `bin\release`. See [manual tests](docs/testing.md) and [publisher signing instructions](docs/signing.md).
