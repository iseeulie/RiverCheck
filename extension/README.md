# RiverCheck Tabs

[English instructions](#english)

Разовая локальная проверка вкладок перед игрой. Расширение работает независимо от приложения Windows. Оно ничего не закрывает.

## Установка на компьютере

Распакуйте архив в постоянную папку. Выберите папку с файлом `manifest.json`. Если скачали весь проект, это папка `extension`. Загружайте только проверенные копии. Расширение не публиковалось в магазинах.

| Браузер | Как установить |
| --- | --- |
| [Chrome](https://developer.chrome.com/docs/extensions/get-started/tutorial/hello-world) | Откройте `chrome://extensions`, включите режим разработчика, нажмите «Загрузить распакованное расширение» и выберите папку. |
| [Edge](https://learn.microsoft.com/en-us/microsoft-edge/extensions/getting-started/extension-sideloading) | Откройте `edge://extensions`, включите режим разработчика, нажмите «Загрузить распакованное расширение» и выберите папку. |
| [Brave](https://support.brave.app/hc/en-us/articles/360017909112-How-can-I-add-extensions-to-Brave) | Перейдите на `brave://extensions`, включите режим разработчика, нажмите «Загрузить распакованное расширение» и выберите папку. |
| [Firefox](https://extensionworkshop.com/documentation/develop/temporary-installation-in-firefox/) | Откройте `about:debugging#/runtime/this-firefox`, нажмите «Загрузить временное дополнение» и укажите файл `manifest.json`. После перезапуска Firefox загрузите его снова. Постоянная установка обычной версии Firefox требует подписи Mozilla. |

## Проверка

1. Откройте RiverCheck Tabs из меню расширений и нажмите **Проверить вкладки**. Всплывающее окно можно переключить на английский язык и тёмную тему. Настройки действуют до закрытия окна.
2. Разверните строку результата. Окна пронумерованы в порядке выдачи браузера, вкладки внутри окна слева направо с единицы. Если окон несколько, номера условны. После перемещения или закрытия вкладок запустите проверку ещё раз.
3. **Лучше закрыть** отмечает известные покерные инструменты. **Проверить** показывает ИИ, программы связи и совпадения по имени. **Неясно** означает комбинацию ключевых слов или нехватку данных. «Без отметки» означает, что проверка не нашла совпадений. Решение принимаете вы. Содержимое страниц и соблюдение правил проверка не определяет.
4. При желании нажмите **Сохранить JSON** и импортируйте файл `RiverCheck-tabs.json` в приложение RiverCheck для Windows. В файле есть названия распознанных сервисов, поэтому обратите внимание, кому вы его показываете.

## Данные

Разрешение [tabs](https://developer.chrome.com/docs/extensions/reference/api/tabs) позволяет читать заголовки и адреса открытых вкладок. Браузер может описать это как доступ к истории. Расширение запрашивает список только при нажатии кнопки, в обычных окнах текущего профиля. Оно не читает историю посещений, текст страниц и переписку. Нет фоновой службы, передачи данных по сети и локального хранилища.

Имена и адреса страниц не сохраняются. До закрытия окна доступны категории, фиксированные названия сервисов, причины, позиции вкладок и счётчики. В JSON попадают только версия формата, категории, фиксированные названия и числа. Файл остаётся в загрузках, пока вы его не удалите. Для других профилей и браузеров повторите проверку отдельно.

## English

RiverCheck Tabs performs a one-time local check before a poker session. It works without the Windows application. You decide what to close.

### Desktop installation

Extract the archive to a permanent folder. Choose the directory containing `manifest.json`, named `extension` in the full source package. Use a trusted copy. This build is not listed in any extension store.

| Browser | Steps |
| --- | --- |
| [Chrome](https://developer.chrome.com/docs/extensions/get-started/tutorial/hello-world) | Open `chrome://extensions`, enable **Developer mode**, select **Load unpacked**, then choose the directory. |
| [Edge](https://learn.microsoft.com/en-us/microsoft-edge/extensions/getting-started/extension-sideloading) | Open `edge://extensions`, enable **Developer mode**, select **Load unpacked**, then choose the directory. |
| [Brave](https://support.brave.app/hc/en-us/articles/360017909112-How-can-I-add-extensions-to-Brave) | Open `brave://extensions`, enable **Developer mode**, select **Load unpacked**, then choose the directory. |
| [Firefox](https://extensionworkshop.com/documentation/develop/temporary-installation-in-firefox/) | Open `about:debugging#/runtime/this-firefox`, select **Load Temporary Add-on**, then select `manifest.json`. Repeat after restarting Firefox. Permanent installation on standard Firefox requires Mozilla signing. |

### Checking tabs

1. Open RiverCheck Tabs from the extensions menu. Select **Scan tabs**. Language and theme switches apply only to the current popup.
2. Expand any result to find its positions. Windows are numbered in the order returned by the browser. Within each window, tabs are numbered from one, left to right. Scan again if you move or close tabs.
3. **Consider closing** marks known poker tools. **Review** includes AI, communication services and name matches. **Uncertain** means a possible keyword match or limited access. Unmarked tabs have no match. Open a page yourself to verify. The check cannot assess page contents or rule compliance.
4. Optionally select **Save JSON** and import `RiverCheck-tabs.json` in RiverCheck for Windows. The report identifies matched services, so be mindful when sharing it.

### Privacy

The [tabs permission](https://developer.mozilla.org/en-US/docs/Mozilla/Add-ons/WebExtensions/API/tabs/query) allows access to titles and addresses of open tabs. Your browser may describe this as access to browsing history. The popup queries regular windows in this profile only when you click Scan. It does not read your history, page contents or messages. There are no background tasks, network requests or persistent add-on storage.

Page addresses and titles are discarded after classification. The popup holds labels, reasons, positions and counts until closed. The optional download contains just the format version, fixed labels, categories and counts. It remains in Downloads until you delete it. Check each browser and profile separately.

### Export / Формат

```json
{"format":"rivercheck-tabs-v1","total":4,"neutral":1,"items":[{"category":"Close","service":"Zeno Solver","count":1},{"category":"Review","service":"ChatGPT","count":1},{"category":"Unknown","service":"Unidentified","count":1}]}
```

Run `node test.mjs` with Node.js 18 or newer for offline tests. The tests use synthetic data and a mock popup. No browser or package installation is needed.
