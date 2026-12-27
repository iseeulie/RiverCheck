# RiverCheck

[English](README.md) · **Deutsch** · [Español](README.es.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md)

[Für Windows herunterladen](https://github.com/iseeulie/RiverCheck/releases/download/v1.0.0-rc.2/RiverCheck-1.0.0-rc.2-win-x64.zip) · [Browser-Erweiterung](https://github.com/iseeulie/RiverCheck/releases/download/v1.0.0-rc.2/RiverCheck-1.0.0-rc.2-tabs.zip) · [Erkennungsfehler melden](https://github.com/iseeulie/RiverCheck/issues/new?template=detection.yml)

Prüfe vor dem Öffnen deines Pokerclients, welche Apps noch laufen und welche Browser-Tabs geöffnet sind. RiverCheck markiert Tools wie **PioSOLVER**, **ChatGPT** und **OBS Studio** und erklärt jede Empfehlung. Du entscheidest, was du schließt. Die Prüfung läuft lokal auf deinem Windows-PC.

**1.0.0-rc.2** ist eine Vorabversion für Windows 10 und 11 x64 mit .NET Framework 4.8. Die EXE-Datei ist unsigniert. Auf der Versionsseite findest du die SHA-256-Prüfsummen.

> **Für erste Tests.** Die Erkennungsgenauigkeit auf unterschiedlichen PCs wird noch geprüft. Nutze die [Checkliste](docs/testing.md) und teste das Schließen zuerst mit entbehrlichen Fenstern und Tabs.

![RiverCheck empfiehlt, PioSOLVER zu schließen, und zeigt die beiden Prozesse an](docs/preview.png)

Beim ersten Start ist die Oberfläche auf Englisch. Wähle unter **Settings → Language** die Sprache **Deutsch** und klicke auf **Done**. Unter **Einstellungen → Sprache** kannst du jederzeit zwischen Deutsch, Englisch, Spanisch, brasilianischem Portugiesisch und Russisch wechseln. Unter **Allgemein** findest du den dunklen Modus und die Katalogupdates. Die Erweiterung hat eine eigene Sprachauswahl.

## Neu in RC2

- Klicke unter **Apps filtern** auf eine Zahl, um nur diese Gruppe zu sehen. Klicke erneut darauf, um den Filter zurückzusetzen. Die Zahlen beziehen sich auch während der Suche auf alle Apps.
- Die Tab-Anzeige zeigt, ob die Tabs geprüft wurden und ob Ergebnisse fehlen könnten. Nach fünf Minuten erinnert **Erneut prüfen** an einen neuen Scan. Das Aktualisieren der Prozesse ändert die Prüfzeit der Tabs nicht.
- **RiverCheck Tabs 1.0.1** erfasst die Prüfzeit minutengenau. Bei älteren Berichten erscheint **Zeit unbekannt**. Aktualisiere die Desktop-App, bevor du neue Berichte importierst.
- Hat ein Prozess mehrere Fenster oder hat sich das Fenster geändert, schließe es selbst. RiverCheck prüft vor der Anfrage erneut, ob es sich um dasselbe Fenster handelt.
- RiverCheck erkennt PioViewer auch ohne Produktangaben und versteht mehr deutsche, spanische und portugiesische Begriffe für Poker-Tools und KI-Assistenten.

## Vor dem Spiel

1. Lade `RiverCheck-1.0.0-rc.2-win-x64.zip` von der [Versionsseite](https://github.com/iseeulie/RiverCheck/releases/tag/v1.0.0-rc.2) herunter. Entpacke die Datei und starte `RiverCheck.exe` ohne Administratorrechte, bevor du den Pokerclient öffnest. Eine Installation ist nicht nötig.
2. Wähle unter **Apps** eine Zeile aus. Du siehst die Begründung, die Prozessnamen und, soweit verfügbar, Angaben zum Herausgeber, zu Modulen und zu verknüpften Prozessen. Unter **Prozesse** findest du auch Hintergrund- und Systemprozesse einzeln aufgelistet. Suche nach Name oder PID. Der Filter **Markiert** zeigt nur rote und orangefarbene Einträge.
3. Wähle unter **Tabs** die Schaltfläche **Tab-Titel prüfen** oder importiere einen Bericht aus der Erweiterung. Für den Titel „Dashboard – GTO Wizard“ empfiehlt RiverCheck **Schließen**. Ein ChatGPT-Tab erhält die Markierung **Prüfen**, damit du selbst nachsehen kannst, was geöffnet ist.
4. Speichere deine Arbeit. Beende die Apps selbst oder wähle **Fenster schließen** und bestätige das einzelne Fenster. Klicke für einen neuen Stand auf **Aktualisieren**. Bei aktivierter Automatik prüft RiverCheck die Prozesse alle 15 Sekunden, solange das Fenster nicht minimiert ist. **Änderungen** zeigt, welche Apps zwischen den Prüfungen hinzugekommen, verschwunden oder neu gestartet worden sind. Prüfe die Tabs separat erneut.
5. Klicke vor dem Spiel auf **RiverCheck beenden** und schließe das Popup der Erweiterung. Die App richtet weder einen Hintergrunddienst noch einen Autostart-Eintrag oder ein Symbol im Infobereich ein. Die Erweiterung bleibt installiert, bis du sie entfernst. Sie führt keine Prüfungen im Hintergrund aus.

## Fenster und Tabs verwalten

- **Fenster schließen** fordert nach deiner Bestätigung ein einzelnes geeignetes Fenster zum regulären Schließen auf. Prüfe zuvor die EXE-Datei, die PID und den Dateipfad. Die App kann zum Speichern auffordern, sich in den Infobereich zurückziehen oder geöffnet bleiben. RiverCheck prüft den Status erneut und zeigt das Ergebnis an. Eine Anfrage unter **Änderungen** belegt noch nicht, dass die App beendet wurde. RiverCheck erzwingt kein Beenden und bietet keine Sammelaktion an.
- Wenn eine Gruppe mehrere geeignete Prozesse enthält, wähle unter **Prozesse** einen davon aus. Bei Hintergrundprozessen, unzugänglichen Fenstern oder geschützten Programmen kann die Aktion fehlen. RiverCheck schließt bekannte Pokerclients, VPNs, Windows-Komponenten und den eigenen Prozess von dieser Funktion aus. Vor der Anfrage prüft die App erneut, ob es noch derselbe Prozess ist und ob er deinem Benutzerkonto gehört.
- **Installierte Apps** öffnet die Windows-Einstellungen. Dort entscheidest du, was du deinstallierst. RiverCheck entfernt keine Dateien.
- Um einen geeigneten Hintergrund-Tab zu schließen, öffne **RiverCheck Tabs**, starte eine Prüfung und klappe den passenden Dienst auf. Prüfe die Fenster- und Tabnummer. Wähle **Schließen…** und bestätige die Aktion. Aktive, angeheftete und andere [geschützte Tabs](extension/README.md#closing-a-tab) musst du selbst schließen. Wenn du nur einen Tab schließen willst, lass das Browserfenster geöffnet. Die Desktop-App schließt keine Tabs anhand eines Titels oder eines importierten Berichts.

## Die Markierungen

| Markierung | Empfehlung |
| --- | --- |
| 🔴 Schließen | Speichere deine Arbeit und beende das erkannte Poker-Tool vor dem Spiel. |
| 🟠 Prüfen | Prüfe die Funktionen des Programms. Mögliche Gründe sind KI, Python, Makros, Bildschirmaufnahmen, Fernzugriff oder ein indirekter Hinweis. |
| 🟡 Unbekannt | Für eine Zuordnung fehlen Informationen. Prüfe Herausgeber und Zweck. Lass unbekannte Systemprozesse weiterlaufen. |
| 🟢 Behalten | Keine unmittelbare Aktion empfohlen. Prüfe bei Bedarf Einstellungen wie Bildschirmfreigabe, Makros und Netzwerkzugriff. |

RiverCheck bewertet laufende Programme ohne Profile für einzelne Pokeranbieter. Prüfe die aktuellen Regeln deiner Pokerplattform. Keine Markierung garantiert, dass du die Regeln einhältst oder dein Konto vor Einschränkungen geschützt ist. Erkennt RiverCheck einen bekannten Pokerclient, überspringt es die Modulprüfung, löscht die Tab-Ergebnisse und fordert dich zum Beenden auf. Manche Clients können unerkannt bleiben.

## Zwei Möglichkeiten zur Tab-Prüfung

- Die **Desktop-App** liest auf Anfrage über Windows UI Automation die verfügbaren Tab-Titel aus. Dabei können private Fenster erfasst werden. Bei minimierten oder unzugänglichen Fenstern können Tabs fehlen. RiverCheck prüft höchstens 16 Fenster und 500 Tabs und wartet etwa sechs Sekunden auf Antworten. Bei manchen Titeln in Form einer Webadresse bleibt nur der Name des erkannten Dienstes erhalten. Andere Adressen werden verworfen.
- **[RiverCheck Tabs](extension/README.md)** prüft Domains und Titel in normalen Fenstern des aktuellen Browserprofils. Das vollständige ZIP-Archiv enthält den Ordner `extension` für Chrome, Edge, Brave und Firefox. Die Installation im Entwicklermodus von Firefox gilt nur bis zum nächsten Neustart. Prüfe weitere Profile einzeln. Der Import einer lokalen JSON-Zusammenfassung ersetzt die bisherigen Ergebnisse. Exportiere die Daten nach Änderungen erneut. [Deutsche Anleitung zur Erweiterung](extension/README.de.md)
- Wenn der Browser langsam reagiert oder hängt, verzichte auf die Titelprüfung und prüfe die Tabs selbst oder mit der Erweiterung.

![Beispiel einer Tab-Übersicht im dunklen Modus](docs/preview-tabs.png)

## Genauigkeit und Datenschutz

- RiverCheck berücksichtigt Namen, Produktbeschreibungen, Dateipfade, ausgewählte Module und bekannte Verbindungen zwischen Eltern- und Unterprozessen. Windows prüft eingebettete Signaturen mithilfe seines lokalen Zwischenspeichers. Der verifizierte Herausgeber kann von der Firma in den Dateieigenschaften abweichen. Ein kleiner Naive-Bayes-Klassifikator ordnet unbekannte Namen anhand der mitgelieferten Beispiele ein. Er lernt nicht aus deiner Nutzung. Fehlalarme und übersehene Programme sind möglich.
- Für geschützte Prozesse, Systemdienste und andere Benutzerkonten sind oft nur wenige Informationen verfügbar. Die App kann nicht feststellen, ob ein Skript Pokerhände analysiert. Sie liest weder Seiteninhalte noch Nachrichten, Browserverlauf oder Passwörter. Ein Netzwerkadapter allein zeigt nicht, ob der Datenverkehr über ein VPN läuft.
- Unter **Bericht** kannst du eine Zusammenfassung speichern, die nur die Anzahl pro Kategorie enthält. Der optionale vollständige Bericht enthält App-Namen, Prozess-IDs und Änderungen. Die Desktop-Berichte enthalten weder Tabs noch Dateipfade. Solange das Popup der Erweiterung geöffnet ist, hält es Kennungen, Titel und Adressen vorübergehend im Arbeitsspeicher, um den ausgewählten Tab zu überprüfen. Die separate JSON-Datei enthält erkannte Dienstnamen, Kategorien, Anzahlen und die auf die Minute abgerundete Prüfzeit. Veröffentliche keine persönlichen Berichte in öffentlichen Fehlermeldungen.
- In `%LOCALAPPDATA%\RiverCheck` können Sprache und Darstellung (`appearance.txt`), persönliche Erinnerungen (`marks.txt`), ein aktualisierter Katalog (`catalog.tsv`) und eine optionale Liste weiterer Programme (`review.txt`, ein absoluter Pfad pro Zeile) gespeichert sein. Der Verlauf der Prüfungen bleibt im Arbeitsspeicher.
- RiverCheck sendet keine Telemetriedaten. Die Einstellungen bieten fünf Sprachen, einen hellen und einen dunklen Modus sowie [manuelle Katalogupdates](docs/updates.md). Bei der manuellen Prüfung auf GitHub ruft die App eine Datendatei ab. App- und Tab-Listen bleiben auf dem PC. Lade neue Versionen der EXE-Datei und der Erweiterung separat herunter. Die Links zu Versionen und Fehlermeldungen öffnen GitHub im Browser.

## Aus dem Quellcode erstellen

Führe die folgenden Befehle im Stammverzeichnis des Repositorys unter Windows x64 aus. Du benötigst den Compiler für .NET Framework 4.8 und WPF. Die Tests der Erweiterung setzen Node.js 18 oder neuer voraus.

```powershell
.\build.cmd
.\test.cmd
node extension/test.mjs
.\scripts\Package.ps1 -Version 1.0.0-rc.2
```

Die EXE-Datei liegt anschließend unter `bin`, die Archive unter `bin\release`. Weitere Hinweise findest du in den Anleitungen für [manuelle Tests](docs/testing.md) und zum [Signieren der Anwendung](docs/signing.md).
