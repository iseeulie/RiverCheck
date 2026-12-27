# RiverCheck updates

RiverCheck includes a [bundled catalog](../data/catalog.tsv) and works offline. A catalog hit only suggests manual review. The desktop app checks the titles that Windows makes available. The browser extension has separate rules and checks domains directly.

Select **Check GitHub** in Settings to fetch the catalog from the public repository configured at build time. A newer revision replaces the local cache. The file header also announces a release version. Open GitHub Releases separately to review it. RiverCheck never downloads or runs program binaries.

Use **Import TSV** with a trusted, complete local file for offline updates. Network paths, links and cloud placeholders are rejected. Select **Reset** and confirm to restore the bundled catalog and remove the cache at `%LOCALAPPDATA%\RiverCheck\catalog.tsv`. Older or equal revisions are ignored. Failed updates leave the previous catalog in place. Startup ignores a corrupt cache.

The only update request is an HTTPS GET to `raw.githubusercontent.com/<owner>/<repo>/main/data/catalog.tsv`. GitHub can see your IP address and standard request metadata. The app sends no process names, paths, tab data, reports, versions or credentials. Redirects and proxies are disabled. The wait limit is 6.5 seconds. The format is validated, but files have no separate digital signature. Use a trusted publisher.

## File format

UTF-8 TSV, LF or CRLF, up to 128 KiB and 2,048 records. Use literal tabs. Each update is a complete snapshot. Example entries below use a reserved example domain.

```tsv
RiverCheck/1	2026122702	1.0.0-rc.2
exe	study	StudyTool.exe
brand	ai	Example AI
domain	ai	chat.example.org
```

| Field | Meaning |
| --- | --- |
| `RiverCheck/1` | Fixed schema identifier |
| `yyyyMMddNN` | Valid calendar date and two-digit sequence. Increment for every change |
| `X.Y.Z` or `X.Y.Z-rc.N` | Published app version. Stable follows all release candidates of the same version |
| `exe` | Exact executable filename with the lowercase `.exe` extension |
| `brand` | Exact product name or standalone brand label in a tab title |
| `vendor` | Exact signer name, only if Windows reports a valid signature |
| `domain` | Exact lowercase ASCII host, without scheme, port, wildcard or path |
| Category | One of `study`, `ai`, `capture`, `remote`, `macro` |

Matching ignores case. A duplicate key of the same kind invalidates the entire file. Labels, explanations and actions are defined by the executable.

## Build

Set [data/repository.txt](../data/repository.txt) to a verified public `owner/repo` before building. Leave it empty for an offline build. Embed the files as `RiverCheck.Repository` and `RiverCheck.Catalog`. Publish the TSV on the `main` branch. Set `AssemblyInformationalVersion` to the release version without a leading `v`. The numeric assembly version is used as a fallback. Update the catalog header only when the corresponding release is available.
