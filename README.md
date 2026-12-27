# RiverCheck

**English** · [Deutsch](README.de.md) · [Español](README.es.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md)

[Download for Windows](https://github.com/iseeulie/RiverCheck/releases/download/v1.0.0-rc.3/RiverCheck-1.0.0-rc.3-win-x64.zip) · [Browser extension](https://github.com/iseeulie/RiverCheck/releases/download/v1.0.0-rc.3/RiverCheck-1.0.0-rc.3-tabs.zip) · [Report a detection issue](https://github.com/iseeulie/RiverCheck/issues/new?template=detection.yml)

Before opening a poker client, check which apps and browser tabs are still running. RiverCheck flags tools such as **PioSOLVER**, **ChatGPT** and **OBS Studio**, explains each suggestion and lets you decide what to close. Checks run locally on Windows.

**1.0.0-rc.3** is a pre-release for Windows 10 and 11 x64 with .NET Framework 4.8. The executable is unsigned. The release includes SHA-256 checksums.

> **For early testing.** Detection accuracy across different PCs is still being evaluated. Use the [manual checklist](docs/testing.md) and try the close controls with disposable windows and tabs first.

## What changed in RC3

- After **Close window**, RiverCheck checks whether the app is still running in the background and counts the other processes in its group.
- **End process** forcibly stops one eligible process after a separate confirmation. Save your work first. RiverCheck then shows which processes are still running.
- Under **Tabs**, select **Check tab titles**, choose a tab and confirm **Close tab**. RiverCheck verifies the target and checks the list again. Imported reports cannot close tabs.

![PioSOLVER with separate Close window and End process buttons](docs/preview.png)

<details>
<summary>Example of ChatGPT running in the background after its window closes</summary>

**End process** is available for a process with one eligible window. If the window closes and the same process stays in the tray, the button remains available during this RiverCheck session. If the app was already hidden at startup, show its window and select **Refresh**. Try quitting from the tray menu first.

![RiverCheck shows ChatGPT running in the background and identifies the process you can end](docs/preview-background.png)

</details>

The app starts in English. In **Settings → Language**, choose English, German, Spanish, Brazilian Portuguese or Russian, then select **Done**. Use **General** for dark mode and catalog updates. The extension has its own language selector.

## Filters and detection

- Select a count under **Filter apps** to show just that group. Select it again to clear the filter. The counts always cover all apps, even during a search.
- The tab shortcut shows whether tabs were checked and flags incomplete results. After five minutes, **Recheck** reminds you to scan again. Refreshing processes leaves the tab time unchanged.
- **RiverCheck Tabs 1.0.1** records the scan time to the minute. Older reports show **Time unknown**. Update the desktop app before importing new reports.
- RiverCheck recognizes PioViewer without product details and understands more German, Spanish and Portuguese terms for poker tools and AI assistants.

## Before you play

1. Download `RiverCheck-1.0.0-rc.3-win-x64.zip` from the [release](https://github.com/iseeulie/RiverCheck/releases/tag/v1.0.0-rc.3), extract it and start `RiverCheck.exe` as a standard user before opening a poker client. No installation required.
2. Select a row in **Apps** for an explanation, process names, available publisher information, modules and related processes. **Processes** lists separate records, including background and system processes. Search by name or PID. **Flagged** shows red and orange results.
3. Under **Tabs**, use **Check tab titles** or import a report from the extension. A tab titled “Dashboard – GTO Wizard” gets a **Close** recommendation. A ChatGPT tab gets **Review** so you can check what is open.
4. Save your work. Quit apps yourself or select **Close window** and confirm the individual window. Click **Refresh** for a new snapshot. Auto refresh checks processes every 15 seconds while the window is not minimized. **Changes** shows which apps appeared, disappeared or restarted between snapshots. Check tabs again separately.
5. **Exit RiverCheck** and close the extension popup before you play. The app installs no background service, startup entry or tray icon. The extension stays installed until you remove it. It runs no background scans.

## Window, process and tab controls

- **Close window** asks one window to close normally after confirmation. The app may ask you to save or continue running in the tray. Check the result after the list refreshes.
- **End process** forcibly stops one eligible process, including one that stayed in the tray after a close request. **You may lose unsaved changes or interrupt active sessions.** Verify the executable name, PID and file path in the separate warning. Cancel if unsure. RiverCheck never ends a process automatically or targets an entire group or process tree.
- After confirmation, RiverCheck checks the PID, start time, path, window state, ownership and permissions again, then verifies the outcome. Other processes may remain or restart. If a group is ambiguous, select an individual PID under **Processes** or use the app’s own menu.
- Forced termination excludes critical, elevated and system processes, other users’ processes, recognized poker clients and VPNs, and RiverCheck itself.
- **Installed apps** opens Windows Settings. You choose what to uninstall there. RiverCheck does not remove files.
- **Close tab** uses Windows accessibility data to verify the browser process, window, tab identity and exact title without reading the page.
- Use a title check less than five minutes old. The title must be unique in that window, the tab must stay in the same position, and the browser must expose a single close button for it.
- RiverCheck skips the last tab in a window and any target whose identity or controls have changed, are ambiguous or are unavailable. It never falls back to keyboard shortcuts or closing the browser. Check the updated result and close the tab manually if necessary.
- **RiverCheck Tabs** can close an eligible background tab on a recognized domain. Expand the service, check the window and tab number, select **Close…** and confirm. The extension leaves active, pinned and other [protected tabs](extension/README.md#closing-a-tab) alone.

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

![The GTO Wizard tab selected in Chrome with the Close tab button](docs/preview-tabs.png)

## Accuracy and privacy

- Rules use names, product descriptions, locations, selected modules and available parent–child links. Windows verifies embedded signatures using its local cache. A verified publisher is distinct from the company named in file metadata. A small naive Bayes classifier uses examples bundled with the source for unfamiliar names. It does not learn from your activity. False positives and missed detections are possible.
- Protected processes, system services and other user accounts often expose limited information. The app cannot tell whether a script is analyzing hands. It does not read page contents, messages, browsing history or passwords. A network adapter alone cannot confirm VPN routing.
- **Report** offers a counts-only summary. An optional full report contains app names, process IDs and changes. Desktop reports omit tabs and file paths. While the extension popup is open, it temporarily keeps identifiers, titles and addresses in memory to verify the tab you select. The separate JSON contains recognized service names, categories, counts and the scan time rounded down to the minute. Keep personal reports out of public issues.
- `%LOCALAPPDATA%\RiverCheck` may contain language and theme (`appearance.txt`), personal reminders (`marks.txt`), an updated catalog (`catalog.tsv`) and an optional list of additional executables (`review.txt`, one absolute path per line). Snapshot history stays in memory.
- No telemetry. Settings include five languages, light and dark themes and [manual catalog updates](docs/updates.md). A manual GitHub check requests a data file without sending app or tab lists. Download new executables and extension versions separately. Release and feedback links open GitHub in your browser.

## Build from source

Run these commands from the repository root on Windows x64 with the .NET Framework 4.8 compiler and WPF. Extension tests use Node.js 18 or newer.

```powershell
.\build.cmd
.\test.cmd
node extension/test.mjs
.\scripts\Package.ps1 -Version 1.0.0-rc.3
```

The executable goes to `bin` and release archives to `bin\release`. See [manual tests](docs/testing.md) and [publisher signing instructions](docs/signing.md).
