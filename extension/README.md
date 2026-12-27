# RiverCheck Tabs

**English** · [Deutsch](README.de.md) · [Español](README.es.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md)

RiverCheck Tabs checks open tabs before a poker session. You can use it independently or export a summary to RiverCheck for Windows.

**RiverCheck Tabs 1.0.1** exports v2 reports. RiverCheck for Windows **1.0.0-rc.2 and later**, including RC4, can import v1 and v2 reports. Version 1.0.0-rc.1 only accepts v1. RC4’s process, service and VPN controls are available only in the Windows app.

## Desktop installation

Extract the archive to a permanent folder. Choose the directory containing `manifest.json`, named `extension` in the full source package. Use a trusted copy. This build is not listed in any extension store.

| Browser | Steps |
| --- | --- |
| [Chrome](https://developer.chrome.com/docs/extensions/get-started/tutorial/hello-world) | Open `chrome://extensions`, enable **Developer mode**, select **Load unpacked**, then choose the directory. |
| [Edge](https://learn.microsoft.com/en-us/microsoft-edge/extensions/getting-started/extension-sideloading) | Open `edge://extensions`, enable **Developer mode**, select **Load unpacked**, then choose the directory. |
| [Brave](https://support.brave.app/hc/en-us/articles/360017909112-How-can-I-add-extensions-to-Brave) | Open `brave://extensions`, enable **Developer mode**, select **Load unpacked**, then choose the directory. |
| [Firefox](https://extensionworkshop.com/documentation/develop/temporary-installation-in-firefox/) | Open `about:debugging#/runtime/this-firefox`, select **Load Temporary Add-on**, then select `manifest.json`. Repeat after restarting Firefox. Permanent installation on standard Firefox requires Mozilla signing. |

## Checking tabs

1. Open **RiverCheck Tabs** and select **Scan tabs**. The initial language is English. Choose English, Deutsch, Español, Português (Brasil) or Русский at the top. Language and theme settings last until the popup closes.
2. Expand a result to find each matching tab. Windows are numbered in the order returned by the browser. Tab numbers start at one for each window. Scan again after moving tabs. Run a separate check for each profile and browser.
3. **Consider closing** marks recognized poker tools. **Review** includes AI services, communication tools and name matches. **Uncertain** means limited access or a possible keyword match. Unmarked tabs have no match. This check can miss tools or produce false positives. It cannot determine compliance with any site's rules.
4. Optionally select **Save JSON** and import `RiverCheck-tabs.json` in RiverCheck for Windows. The report identifies matching services. Review it before sharing.

On `app.gtowizard.com/solutions`, a tab titled “Dashboard – GTO Wizard” gets **Consider closing**. The same title on `example.org` gets **Review** with no close button. Some exact study titles can still trigger a recommendation on local files or when the address is unavailable. Check those tabs manually. The extension also looks for signs of articles and guides in all five languages.

## Closing a tab

A scan leaves all tabs open. For an eligible tab, select **Close…** beside its window and tab number. Verify the service name and position, then select **Close this tab** or **Cancel**. Only one tab can be selected. Saving or importing a report never closes a tab.

Save any work first. Unsaved edits may be lost. If you are unsure which tab is listed, cancel and inspect it in the browser.

- **Check manually** means the match relies on a title, keywords or incomplete information. The popup only offers closing for known service domains.
- **Protected** includes active, pinned, highlighted, audible, muted, hidden, discarded, loading or incomplete tabs. Private tabs are excluded.
- Immediately before closing, the popup rechecks the tab ID, window, position, URL, title and protection flags. If the tab changed or became unavailable, the extension skips closing it. The browser offers separate operations for reading and closing, so a change in that brief interval remains possible.
- After each attempt the extension checks the list again. If the refresh fails, check the browser yourself and start a new scan.

## Privacy

The [tabs permission](https://developer.mozilla.org/en-US/docs/Mozilla/Add-ons/WebExtensions/API/tabs/query) provides titles and addresses for open tabs. Your browser may describe this as access to browsing history. The popup requests the tab list on **Scan tabs** and refreshes it after a confirmed close attempt. There are no background tasks, network requests or persistent extension storage. The extension does not inspect page contents, messages or browsing history.

While the popup is open, eligible targets retain their browser identifiers, positions, addresses and titles in memory for verification. A new scan replaces them. Closing the popup clears them. The optional JSON file contains only the format version, scan time to the minute, fixed service labels, categories and counts. Tab addresses, titles, positions and browser identifiers are excluded. The file remains in Downloads until deleted.

## Sample export

`scannedMinute` counts whole minutes since 1970-01-01 00:00 UTC. It records when the scan ran. Saving the same results later keeps the original time. A v1 report has no timestamp. For current results, scan again and save a new file.

```json
{
  "format": "rivercheck-tabs-v2",
  "scannedMinute": 29453760,
  "total": 4,
  "neutral": 1,
  "items": [
    {
      "category": "Close",
      "service": "GTO Wizard",
      "count": 1
    },
    {
      "category": "Review",
      "service": "ChatGPT",
      "count": 1
    },
    {
      "category": "Unknown",
      "service": "Unidentified",
      "count": 1
    }
  ]
}
```

## Offline tests

From the source directory, run `node extension/test.mjs` with Node.js 18 or newer. Synthetic tests use an in-memory popup and simulated browser calls. They cannot access real tabs.
