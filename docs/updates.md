# Обновления RiverCheck / RiverCheck updates

## Русский

RiverCheck работает без сети. В программу встроен [справочник](../data/catalog.tsv) с именами приложений, продуктов, издателей и доменов. Для проверки издателя используется только подпись, которую Windows признала действительной. Совпадение даёт рекомендацию проверить программу вручную. Результат по вкладке зависит от текста её заголовка. Сайт с похожим заголовком может дать ложное совпадение.

### Как обновить справочник

1. **Через GitHub.** Запустите проверку обновлений вручную. Если сборка настроена на публичный репозиторий, RiverCheck запросит один файл и установит более новую ревизию. В заголовке файла также указана опубликованная версия программы. Страницу Releases можно открыть отдельно. Утилита не загружает и не запускает установщики.
2. **Без сети.** Возьмите полный файл `catalog.tsv` из доверенного источника и выберите импорт. Нужна локальная копия файла. Сетевые пути, ссылки, облачные заполнители и файлы других форматов не принимаются.
3. **Откат.** Восстановите встроенную базу, чтобы удалить кэш `%LOCALAPPDATA%\RiverCheck\catalog.tsv`. Откат полезен после ошибочного импорта. До отката более старые и одинаковые ревизии игнорируются.

Если файл повреждён или сервер недоступен, текущий справочник остаётся в работе. При запуске программа игнорирует нечитаемый кэш и использует встроенные данные.

### Сеть и доверие

При проверке выполняется GET по HTTPS на `raw.githubusercontent.com/<owner>/<repo>/main/data/catalog.tsv`. GitHub видит IP-адрес соединения и стандартные данные запроса. В запрос не включаются имена процессов, пути, адреса вкладок, отчёты, локальные версии или учётные данные. Перенаправления и системный прокси отключены. Ожидание ответа ограничено 6,5 секунды. При блокировке прямого соединения воспользуйтесь импортом.

Файл проходит проверку формата. Отдельной цифровой подписи у него нет. Доверяйте только проверенному издателю. Импортированный файл не может изменить адрес обновлений, добавить исполняемый код или задать текст для вывода пользователю.

## English

RiverCheck includes a [bundled catalog](../data/catalog.tsv) and works offline. A catalog hit only suggests manual review. A domain match uses the text in the tab title, which can be misleading.

**Check for updates** explicitly to fetch the catalog from the public repository configured at build time. A newer revision replaces the local cache. The file header also announces a release version. Open GitHub Releases separately to review it. RiverCheck never downloads or runs program binaries.

**Import** a trusted, complete local TSV file for offline updates. Network paths, links and cloud placeholders are rejected. **Restore the bundled catalog** to remove the cache at `%LOCALAPPDATA%\RiverCheck\catalog.tsv`. Older or equal revisions are ignored. Failed updates leave the previous catalog in place. Startup ignores a corrupt cache.

The only update request is an HTTPS GET to `raw.githubusercontent.com/<owner>/<repo>/main/data/catalog.tsv`. GitHub can see your IP address and standard request metadata. The app sends no process names, paths, tab data, reports, versions or credentials. Redirects and proxies are disabled. The wait limit is 6.5 seconds. The format is validated, but files have no separate digital signature. Use a trusted publisher.

## Формат / File format

UTF-8 TSV, LF or CRLF, up to 128 KiB and 2,048 records. Use literal tabs. Each update is a complete snapshot. Example entries below use a reserved example domain.

```tsv
RiverCheck/1	2026122701	1.0.0-rc.1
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

### Сборка / Build

Set [data/repository.txt](../data/repository.txt) to a verified public `owner/repo` before building. Leave it empty for an offline build. Embed the files as `RiverCheck.Repository` and `RiverCheck.Catalog`. Publish the TSV on the `main` branch. Set `AssemblyInformationalVersion` to the release version without a leading `v`. The numeric assembly version is used as a fallback. Update the catalog header only when the corresponding release is available.
