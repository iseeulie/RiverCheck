# Manual checks

Use a separate test profile on Windows 10 or 11 x64 with .NET Framework 4.8. Keep poker clients, real conversations, personal tabs and unsaved work closed. Record the OS, app, extension and catalog versions for each run. Mark skipped scenarios separately from failures.

## Test tabs

Save each line below as a separate UTF-8 HTML file. Use the first for a mock study page and the second for a neutral tab. These files require no internet connection.

```html
<!doctype html><meta charset="utf-8"><title>Dashboard – GTO Wizard</title>
<!doctype html><meta charset="utf-8"><title>RC-Test-Only</title>
```

## Desktop app

### RC4 advanced mode

Run `test.cmd` from the source directory for the synthetic process, service and VPN cases. **RC4 has not been tested stopping live services or disconnecting live VPN tunnels.** Use simulated targets for these actions. Keep the manual checks below read-only for services and VPNs. Never disconnect a connection that supports a remote session or another user's work.

| Scenario | Expected behavior |
| --- | --- |
| Session controls | Start with **Advanced mode** off. Enable it next to the tab status. **Services** and **VPN** appear. Changing tabs alone sends no stop or disconnect request. Disable it, then restart with it enabled. Both times the additional tabs should disappear and previous VPN results should clear. |
| Background process | Start a disposable, ordinary user process with no window. In **Processes**, select its PID. Standard mode should explain the restriction. With **Advanced mode** on, check that an eligible PID has **End process**. Verify the executable and path, then cancel. The target should remain running. Simulate missing service data, PID reuse, a changed path or a new window and verify the action is blocked. |
| Explanations | Use sample rows for Codex Sandbox, a service host, Windows, a different account, a VPN and a group with several independent PIDs. Verify that the reason or suggested next step is specific. None of these rows should offer a forced stop of the whole group or a service host. A recommendation alone must never grant permission. |
| Service inventory | Compare the visible service names and PIDs with a read-only view of Windows Services or Task Manager. Some entries may be inaccessible. Simulate an unavailable service list and verify that it is distinguished from an empty result. A normal refresh must never request elevation. |
| Simulated service stop | Use a matching signed utility fixture. Check that only a standalone, stoppable service with permission and no running dependents qualifies. Reject a changed process, mismatched signature or path, shared host, protected service, VPN or unrecognized service. Check that pending, restarted and unverified outcomes are distinct from a confirmed stop. |
| VPN check | Opening **VPN** should wait for **Check VPN**. Run the manual check only in a test profile. Verify that process refresh does not advance the VPN timestamp. Check results in the provider's app. A running process or adapter alone must never enable **Disconnect**. Sota Connect requires its own app. |
| Simulated VPN disconnect | Use a verified Mullvad fixture or an active Windows RAS profile owned by the test user. Verify the warning covers a public IP change, possible connection loss and Mullvad's effect on other users. Reject ambiguous profiles, shared profiles, stale results after two minutes, changed tunnels and unverified clients. A failed status check or reconnect must never count as a confirmed disconnection. |
| Confirmation and privacy | In simulated scenarios, cancel each confirmation and check that no action was sent. Confirm one test target and verify its identity is checked again before the request and the result is checked afterwards. Verify reports omit service inventory, VPN profile names, tunnel addresses and status output. Use distinct sample names for apps and VPN profiles. |
| Layout | Check all five languages in both themes at 100% and 150% display scaling. Verify the toggle, six tabs, reason text, long service names, PID search and confirmation dialogs at the minimum window size. Repeat using keyboard navigation. |

### Standard process controls

Use only a disposable test program that can minimize to the tray, with no work in progress. Leave other programs alone. Check the test executable name, PID and path before confirming anything.

1. Leave **Advanced mode** off. Start RiverCheck while the target is hidden in the tray. Verify that **End process** is unavailable for that PID. Show its single window and refresh. Verify that the action now appears.
2. Select **Close window** and confirm. For a program configured to stay in the tray, check that its original PID still appears after refresh. Wait for another refresh and check that **End process** remains available for that same instance.
3. Select **End process**, read the separate warning and cancel. Verify that the process remains. Repeat and confirm only for the disposable test PID. Check that RiverCheck verifies the result. If other processes from the same app remain, verify that the display reflects this.
4. Open the confirmation again with a new test instance. Before confirming, exit that instance independently and start another copy. Confirm the stale selection. The new process must stay open. Repeat with two independent windows on one PID and verify that the action is unavailable.
5. Use synthetic tests to check exclusions for system, elevated, critical and other users’ processes, known clients and VPNs. Never attempt to stop a real protected process.

### Filters and detection

- Select each nonzero app count. Verify the app list filters without sending any close request. Select the same count again and check that the entire list returns.
- Start without checking tabs. Opening the tab shortcut must not scan a browser. Check titles on demand, then refresh processes. Only the process timestamp should change. Recheck the tab status after five minutes with auto refresh both on and off.
- Import a version 1 report, then a version 2 report from RiverCheck Tabs 1.0.1. The first must show **Time unknown**. The second must show the original scan time, including after a fresh import of the same file. An old report should prompt a recheck. Test dates in the future should prompt a clock check.
- Use a disposable process with two independent windows. Check that no close request is available for the process. If a single target changes while confirmation is open, neither window should receive the request.
- Verify PioViewer detection without product information and check that unrelated names such as PioViewerNotes do not match. Use synthetic fixtures for identification tests.

### Baseline checks

| Scenario | Expected behavior |
| --- | --- |
| First launch | Start RiverCheck as a standard user in a fresh profile. English is the default even on a system configured for another language. |
| Language | In Settings, open Language and switch between English, Deutsch, Español, Português (Brasil) and Русский. Save each selection and restart. The saved preference takes precedence over the default. Check navigation, labels, explanations, dialogs and reports. |
| Appearance | Check both themes at 100% and 150% scaling. Verify text contrast, button visibility and keyboard access. Restart to confirm the saved theme. |
| Processes | Open Notepad and refresh. Find it in Apps and Processes. Close it manually and refresh. Check the entry in Changes. |
| Close window | Use a disposable, eligible app with a single visible window. Select its process and click **Close window**. Cancel first and confirm the window stays open. Repeat and confirm. Only the selected window should receive a normal close request. Check the refreshed result and verify an unrelated test app stays open. |
| Close safeguards | If a test app asks to save or stays in the tray, verify the result reflects the remaining process. A stale selection or a process without an eligible window must never close another app. Never test on a live poker client or essential Windows process. |
| Installed apps | Click **Installed apps**. Confirm that the Windows Settings page opens and nothing is uninstalled. Leave Settings without uninstalling anything. |
| Labels | Compare explanations for a solver and an ordinary app. Enable Flagged. Only Close and Review rows should remain. |
| Rule updates | Copy the [catalog](../data/catalog.tsv), increment the last two revision digits by one and import it. Restart offline and verify the version. A malformed header must be rejected without losing the active catalog. Restore the bundled version. See the [format](updates.md). |
| Exit | Use the exit button. In Task Manager, verify that `RiverCheck.exe` has exited and the test browser remains open. Repeat with the window close button. |

## Tabs and privacy

| Scenario | Expected behavior |
| --- | --- |
| Desktop title check | Open both test pages in a visible, regular browser window. Check tab titles manually in RiverCheck. Expect a close recommendation for `Dashboard – GTO Wizard` only. Record titles missing from the browser interface separately. |
| Desktop tab close | Use a disposable profile and save your work. After **Check tab titles**, select a test tab with a uniquely identifiable close button. Choose **Close tab**, cancel and verify both tabs remain. Repeat and confirm. Check the refreshed result and verify that only the selected tab disappeared. If the browser does not expose an eligible control, record the case as unsupported and close it manually. |
| Desktop tab safeguards | In a test window with a single tab, verify that the last tab cannot be closed from RiverCheck. With two tabs, change the selected tab's title or replace it with a different tab with the same title before confirmation. The changed target must be skipped. An ambiguous, missing or unavailable control must never trigger a global shortcut or a browser window close. |
| Extension | In a disposable browser profile, open [RiverCheck Tabs](../extension/README.md) and select a language. Verify the popup labels and recommendations for all five languages. The desktop app's language should stay unchanged. |
| Close one tab | Use an accessible, unchanged test tab with no unsaved work. Keep a second tab open. Request closure in the extension, then cancel and verify both tabs remain. Repeat, confirm and verify that only the selected tab closes. Check the updated result. |
| Stale results | If the browser allows it, navigate the selected tab elsewhere between scanning and confirmation. The extension must leave the changed tab alone. If the tab becomes inaccessible, check that no other tab closes. |
| Import | Save JSON from the extension or use the sample in its instructions. Import it into RiverCheck after a desktop title check. Compare categories and counts. Verify that imported rows never offer **Close tab**, even when a matching tab is still open. A truncated JSON file must be rejected. |
| Reports | Reopen both test pages. Save a desktop report. Confirm that it omits `RC-Test-Only`, tab URLs and full paths. Verify that extension JSON contains only fixed service names, categories, format, counts and the scan time in UTC minutes. Keep reports private. |

## Release candidate status

This build is for supervised testing on a small number of PCs. Automated Windows Server builds, offscreen layout checks and simulated browser tests establish that specific cases work. They do not measure real-world detection accuracy or prove stability on consumer PCs.

Before a stable release, record results on independent Windows 10 and Windows 11 x64 systems. Include Chrome, Edge, Brave and Firefox, multi-window layouts and more than one display scale. Use test profiles. Check both missed detections and false positives, the normal window-close request, canceling a close, browser tab changes and clean application exit. Investigate any loss of desktop responsiveness before wider distribution. Publish a trusted signed build and verify it after download.

Keep process lists, private titles, screenshots, VPN profile names, addresses and diagnostic output off public issues. Report only the software or provider name, expected action, observed action, app version, browser version and Windows version.
