# Ручная проверка / Manual checks

## Русский

План для Windows 10 и 11 x64 с .NET Framework 4.8. Выполняйте сценарии в отдельном тестовом профиле без открытого покерного клиента и личных вкладок. Для каждого запуска запишите версию системы, приложения и базы. Помечайте непройденные сценарии отдельно от тех, которые не запускали.

| Сценарий | Что проверить |
| --- | --- |
| Запуск и список | Без прав администратора запустите RiverCheck. Откройте Блокнот, обновите список и найдите его в приложениях и процессах. Закройте Блокнот вручную. После обновления проверьте изменения. |
| Вкладки | Сохраните два тестовых HTML-файла из примера ниже в UTF-8. Откройте их в обычном видимом окне поддерживаемого браузера. Запустите проверку вкладок вручную. Для `Zeno – study` ожидается рекомендация закрыть вкладку. Нейтральный заголовок не должен получить эту отметку. Если браузер не передал заголовки, запишите это отдельно. |
| Отметки | Сравните отметки и пояснения у солвера и обычной программы. Включите «С отметками». В списке должны остаться только «Закрыть» и «Проверить». |
| Язык и тема | Переключите русский и английский, светлую и тёмную темы. Проверьте подписи, контраст, причины отметок и доступность кнопок при масштабе 100% и 150%. После перезапуска проверьте сохранённые настройки. |
| Импорт | В копии [справочника](../data/catalog.tsv) увеличьте последние две цифры ревизии на единицу и импортируйте TSV. Перезапустите приложение без сети и проверьте версию. Испорченный заголовок файла должен вызвать ошибку без потери рабочей базы. Восстановите встроенную базу. [Формат файла](updates.md). |
| Импорт вкладок | Сохраните JSON из [расширения](../extension/README.md) или скопируйте тестовый JSON из его инструкции. Импортируйте файл в RiverCheck и сверьте категории и счётчики с исходными данными. Обрезанный JSON должен вызвать ошибку. |
| Отчёт | Пока вкладки открыты, сохраните отчёт локально. Проверьте, что в нём нет маркера `RC-Test-Only`, адресов вкладок и полных путей. Не публикуйте файл. |
| Выход | Нажмите кнопку выхода. В Диспетчере задач проверьте отсутствие `RiverCheck.exe`. Тестовый браузер должен остаться открытым. Повторите с крестиком окна. |

Каждую строку сохраните как отдельный HTML-файл.

```html
<!doctype html><meta charset="utf-8"><title>Zeno – study</title>
<!doctype html><meta charset="utf-8"><title>RC-Test-Only</title>
```

## English

Use this checklist on Windows 10 and 11 x64 with .NET Framework 4.8. Use a separate test profile with no poker client or personal tabs open. Record the OS, app and catalog versions per run. Distinguish failures from checks you skipped.

| Scenario | Expected behavior |
| --- | --- |
| Startup and list | Run as a standard user. Open Notepad, refresh and locate it in both application and process views. Close Notepad manually and refresh the changes view. |
| Tabs | Save each HTML line above as a separate UTF-8 file. Open both in a visible, regular window of a supported browser. Scan tabs manually. Expect a close recommendation for `Zeno – study` only. Record missing browser titles separately. |
| Labels | Compare the reasons for a solver and an ordinary app. Enable Flagged. Only Close and Review rows should remain. |
| Preferences | Switch between English and Russian, then light and dark themes. Check labels, contrast, explanations and buttons at 100% and 150% scaling. Restart to check saved preferences. |
| Import | Copy the [catalog](../data/catalog.tsv), increment the last two revision digits by one and import it. Restart offline and verify the version. A malformed header must be rejected without losing the active catalog. Restore the bundled version. See the [format](updates.md). |
| Tab import | Save JSON from the [extension](../extension/README.md) or copy its sample JSON. Import it in RiverCheck and compare categories and counts with the input. A truncated JSON file should be rejected. |
| Report | With the test tabs still open, save a local report. Confirm it omits `RC-Test-Only`, tab URLs and full paths. Keep the report private. |
| Exit | Use the exit button. In Task Manager, check that `RiverCheck.exe` has exited and the test browser remains open. Repeat with the window close button. |
