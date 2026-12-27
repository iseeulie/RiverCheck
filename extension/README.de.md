# RiverCheck Tabs

[English](README.md) · **Deutsch** · [Español](README.es.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md)

Mit RiverCheck Tabs prüfst du vor einer Pokersitzung deine offenen Tabs. Du kannst die Erweiterung eigenständig nutzen oder eine Zusammenfassung für RiverCheck unter Windows exportieren.

**RiverCheck Tabs 1.0.1** exportiert Berichte im Format v2. RiverCheck für Windows **ab 1.0.0-rc.2** einschließlich RC4 liest die Formate v1 und v2. Version 1.0.0-rc.1 unterstützt nur v1. Die neuen Funktionen für Prozesse, Dienste und VPN in RC4 stehen nur in der Windows-App zur Verfügung.

## Installation auf dem Computer

Entpacke das Archiv in einen Ordner, den du dauerhaft behältst. Wähle bei der Installation den Ordner mit der Datei `manifest.json`. Im vollständigen Quellcodepaket heißt er `extension`. Verwende eine Kopie aus einer vertrauenswürdigen Quelle. Diese Version ist in keinem Erweiterungsshop erhältlich.

| Browser | Anleitung |
| --- | --- |
| [Chrome](https://developer.chrome.com/docs/extensions/get-started/tutorial/hello-world) | Öffne `chrome://extensions`, aktiviere den **Entwicklermodus**, klicke auf **Entpackte Erweiterung laden** und wähle den Ordner aus. |
| [Edge](https://learn.microsoft.com/en-us/microsoft-edge/extensions/getting-started/extension-sideloading) | Öffne `edge://extensions`, aktiviere den **Entwicklermodus**, klicke auf **Entpackte Dateien laden** und wähle den Ordner aus. |
| [Brave](https://support.brave.app/hc/en-us/articles/360017909112-How-can-I-add-extensions-to-Brave) | Öffne `brave://extensions`, aktiviere den **Entwicklermodus**, klicke auf **Entpackte Erweiterung laden** und wähle den Ordner aus. |
| [Firefox](https://extensionworkshop.com/documentation/develop/temporary-installation-in-firefox/) | Öffne `about:debugging#/runtime/this-firefox`, klicke auf **Temporäres Add-on laden** und wähle `manifest.json` aus. Wiederhole diesen Schritt nach jedem Neustart von Firefox. Für eine dauerhafte Installation in der Standardversion von Firefox ist eine Signatur von Mozilla erforderlich. |

## Tabs prüfen

1. Öffne **RiverCheck Tabs**. Die Oberfläche startet auf Englisch. Oben kannst du zwischen English, Deutsch, Español, Português (Brasil) und Русский wählen. Klicke auf **Tabs prüfen**. Sprache und Darstellung bleiben eingestellt, bis du das Popup schließt.
2. Klappe einen Treffer auf, um die zugehörigen Tabs zu finden. Die Fenster sind in der Reihenfolge nummeriert, in der der Browser sie meldet. Die Tabnummern beginnen in jedem Fenster bei eins. Prüfe nach dem Verschieben von Tabs erneut. Prüfe jeden Browser und jedes Profil separat.
3. **Schließen empfohlen** kennzeichnet erkannte Poker-Tools. **Prüfen** umfasst KI-Dienste, Kommunikationstools und Treffer anhand des Namens. **Unklar** bedeutet, dass nur eingeschränkte Informationen vorliegen oder einzelne Schlüsselwörter auf einen Treffer hindeuten. Bei unmarkierten Tabs gab es keinen Treffer. Die Erweiterung kann Tools übersehen oder Fehlalarme auslösen. Sie kann nicht feststellen, ob du die Regeln einer Pokerplattform einhältst.
4. Bei Bedarf kannst du **JSON speichern** wählen und die Datei `RiverCheck-tabs.json` in RiverCheck für Windows importieren. Der Bericht nennt die erkannten Dienste. Prüfe ihn vor der Weitergabe.

Auf `app.gtowizard.com/solutions` erhält ein Tab mit dem Titel „Dashboard – GTO Wizard“ die Empfehlung **Schließen empfohlen**. Auf `example.org` führt derselbe Titel zu **Prüfen**. Die Schaltfläche zum Schließen fehlt dort. Bei lokalen Dateien oder fehlender Adresse genügen bestimmte exakte Titel für eine Empfehlung. Prüfe solche Tabs selbst. Die Erweiterung achtet in allen fünf Sprachen auf Hinweise zu Artikeln und Anleitungen.

## Einen Tab schließen

Bei der Prüfung bleiben alle Tabs geöffnet. Wenn sich ein Tab über die Erweiterung schließen lässt, wähle **Schließen…** neben seiner Fenster- und Tabnummer. Prüfe den Dienstnamen und die Position. Wähle anschließend **Tab schließen** oder **Abbrechen**. Du kannst jeweils einen Tab auswählen. Beim Speichern oder Importieren eines Berichts bleiben die Tabs geöffnet.

Speichere zuerst deine Arbeit. Ungespeicherte Änderungen können verloren gehen. Wenn du nicht sicher bist, welcher Tab gemeint ist, brich ab und prüfe ihn im Browser.

- **Selbst prüfen** bedeutet, dass die Zuordnung auf dem Titel, auf Schlüsselwörtern oder auf unvollständigen Angaben beruht. Das Popup bietet das Schließen nur bei bekannten Dienst-Domains an.
- **Geschützt** sind aktive, angeheftete, markierte, hörbare, stummgeschaltete, ausgeblendete oder aus dem Arbeitsspeicher entladene Tabs. Auch Tabs, die noch laden oder zu denen Angaben fehlen, sind geschützt. Private Tabs werden ausgelassen.
- Unmittelbar vor dem Schließen prüft die Erweiterung die Tab-ID, das Fenster, die Position, die URL, den Titel und die Schutzmerkmale erneut. Hat sich der Tab verändert oder ist er nicht mehr verfügbar, unterbleibt die Aktion. Der Browser behandelt das Auslesen und das Schließen als getrennte Vorgänge. Im kurzen Zeitraum dazwischen kann sich der Tab noch ändern.
- Nach jedem Versuch prüft die Erweiterung die Liste erneut. Schlägt die Aktualisierung fehl, sieh selbst im Browser nach und starte eine neue Prüfung.

## Datenschutz

Über die [Berechtigung für Tabs](https://developer.mozilla.org/en-US/docs/Mozilla/Add-ons/WebExtensions/API/tabs/query) erhält die Erweiterung die Titel und Adressen offener Tabs. Dein Browser kann diese Berechtigung als Zugriff auf den Browserverlauf beschreiben. Das Popup ruft die Liste ab, wenn du **Tabs prüfen** auswählst, und aktualisiert sie nach jedem bestätigten Schließversuch. Die Erweiterung führt keine Hintergrundaufgaben aus, stellt keine Netzwerkanfragen und speichert keine Daten dauerhaft im Erweiterungsspeicher. Sie liest weder Seiteninhalte noch Nachrichten oder den Browserverlauf.

Solange das Popup geöffnet ist, bleiben die Browserkennungen, Positionen, Adressen und Titel der zum Schließen angebotenen Tabs zur Überprüfung im Arbeitsspeicher. Eine neue Prüfung ersetzt diese Daten. Beim Schließen des Popups werden sie gelöscht. Die optionale JSON-Datei enthält nur die Formatversion, die Prüfzeit auf die Minute genau, fest vorgegebene Dienstnamen, Kategorien und die Anzahl der Tabs. Tab-Adressen, Titel, Positionen und Browserkennungen sind nicht enthalten. Die Datei bleibt im Download-Ordner, bis du sie löschst.

## Beispiel für einen Export

`scannedMinute` zählt die vollen Minuten seit dem 1. Januar 1970 um 00:00 Uhr UTC. Der Wert gibt den Zeitpunkt der Prüfung an und bleibt beim späteren Speichern unverändert. Berichte im Format v1 enthalten keine Zeitangabe. Für aktuelle Ergebnisse prüfe die Tabs erneut und speichere eine neue Datei.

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

## Offline-Tests

Führe im Stammverzeichnis des Quellcodes mit Node.js 18 oder neuer den Befehl `node extension/test.mjs` aus. Die Tests verwenden ein Popup im Arbeitsspeicher und simulierte Browseraufrufe. Sie haben keinen Zugriff auf echte Tabs.
