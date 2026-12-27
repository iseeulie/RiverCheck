# RiverCheck

[English](README.md) · **Deutsch** · [Español](README.es.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md)

[Für Windows herunterladen](https://github.com/iseeulie/RiverCheck/releases/download/v1.0.0-rc.3/RiverCheck-1.0.0-rc.3-win-x64.zip) · [Browser-Erweiterung](https://github.com/iseeulie/RiverCheck/releases/download/v1.0.0-rc.3/RiverCheck-1.0.0-rc.3-tabs.zip) · [Erkennungsfehler melden](https://github.com/iseeulie/RiverCheck/issues/new?template=detection.yml)

Prüfe vor dem Öffnen deines Pokerclients, welche Apps noch laufen und welche Browser-Tabs geöffnet sind. RiverCheck markiert Tools wie **PioSOLVER**, **ChatGPT** und **OBS Studio** und erklärt jede Empfehlung. Du entscheidest, was du schließt. Die Prüfung läuft lokal auf deinem Windows-PC.

**1.0.0-rc.3** ist eine Vorabversion für Windows 10 und 11 x64 mit .NET Framework 4.8. Die EXE-Datei ist unsigniert. Auf der Versionsseite findest du die SHA-256-Prüfsummen.

> **Für erste Tests.** Die Erkennungsgenauigkeit auf unterschiedlichen PCs wird noch geprüft. Nutze die [Checkliste](docs/testing.md) und teste das Schließen zuerst mit entbehrlichen Fenstern und Tabs.

![RiverCheck empfiehlt, PioSOLVER zu schließen, und zeigt die beiden Prozesse an](docs/preview.png)

Beim ersten Start ist die Oberfläche auf Englisch. Wähle unter **Settings → Language** die Sprache **Deutsch** und klicke auf **Done**. Unter **Einstellungen → Sprache** kannst du jederzeit zwischen Deutsch, Englisch, Spanisch, brasilianischem Portugiesisch und Russisch wechseln. Unter **Allgemein** findest du den dunklen Modus und die Katalogupdates. Die Erweiterung hat eine eigene Sprachauswahl.

## Neu in RC3

**Prozess beenden** ist verfügbar, wenn der Prozess ein einzelnes geeignetes Fenster hat. Die Schaltfläche bleibt verfügbar, wenn derselbe Prozess während der RiverCheck-Sitzung in den Hintergrund wechselt. War die App beim Start von RiverCheck bereits ausgeblendet, öffne ihr Fenster und klicke auf **Aktualisieren**. Versuche zuerst, die App über das Menü ihres Symbols im Infobereich regulär zu beenden.

**Tab schließen** ist für geeignete Tabs verfügbar, die bei der Titelprüfung in der Desktop-App gefunden wurden. Über importierte Berichte lassen sich keine Tabs schließen.

## Filter und Erkennung

- Klicke unter **Apps filtern** auf eine Zahl, um nur diese Gruppe zu sehen. Klicke erneut darauf, um den Filter zurückzusetzen. Die Zahlen beziehen sich auch während der Suche auf alle Apps.
- Die Tab-Anzeige zeigt, ob die Tabs geprüft wurden und ob Ergebnisse fehlen könnten. Nach fünf Minuten erinnert **Erneut prüfen** an einen neuen Scan. Das Aktualisieren der Prozesse ändert die Prüfzeit der Tabs nicht.
- **RiverCheck Tabs 1.0.1** erfasst die Prüfzeit minutengenau. Bei älteren Berichten erscheint **Zeit unbekannt**. Aktualisiere die Desktop-App, bevor du neue Berichte importierst.
- RiverCheck erkennt PioViewer auch ohne Produktangaben und versteht mehr deutsche, spanische und portugiesische Begriffe für Poker-Tools und KI-Assistenten.

## Vor dem Spiel

1. Lade `RiverCheck-1.0.0-rc.3-win-x64.zip` von der [Versionsseite](https://github.com/iseeulie/RiverCheck/releases/tag/v1.0.0-rc.3) herunter. Entpacke die Datei und starte `RiverCheck.exe` ohne Administratorrechte, bevor du den Pokerclient öffnest. Eine Installation ist nicht nötig.
2. Wähle unter **Apps** eine Zeile aus. Du siehst die Begründung, die Prozessnamen und, soweit verfügbar, Angaben zum Herausgeber, zu Modulen und zu verknüpften Prozessen. Unter **Prozesse** findest du auch Hintergrund- und Systemprozesse einzeln aufgelistet. Suche nach Name oder PID. Der Filter **Markiert** zeigt nur rote und orangefarbene Einträge.
3. Wähle unter **Tabs** die Schaltfläche **Tab-Titel prüfen** oder importiere einen Bericht aus der Erweiterung. Für den Titel „Dashboard – GTO Wizard“ empfiehlt RiverCheck **Schließen**. Ein ChatGPT-Tab erhält die Markierung **Prüfen**, damit du selbst nachsehen kannst, was geöffnet ist.
4. Speichere deine Arbeit. Beende die Apps selbst oder wähle **Fenster schließen** und bestätige das einzelne Fenster. Klicke für einen neuen Stand auf **Aktualisieren**. Bei aktivierter Automatik prüft RiverCheck die Prozesse alle 15 Sekunden, solange das Fenster nicht minimiert ist. **Änderungen** zeigt, welche Apps zwischen den Prüfungen hinzugekommen, verschwunden oder neu gestartet worden sind. Prüfe die Tabs separat erneut.
5. Klicke vor dem Spiel auf **RiverCheck beenden** und schließe das Popup der Erweiterung. Die App richtet weder einen Hintergrunddienst noch einen Autostart-Eintrag oder ein Symbol im Infobereich ein. Die Erweiterung bleibt installiert, bis du sie entfernst. Sie führt keine Prüfungen im Hintergrund aus.

## Fenster, Prozesse und Tabs verwalten

- **Fenster schließen** fordert nach deiner Bestätigung ein einzelnes Fenster zum regulären Schließen auf. Die App kann zum Speichern auffordern oder im Infobereich weiterlaufen. Prüfe das Ergebnis, sobald sich die Liste aktualisiert hat.
- **Prozess beenden** erzwingt das Beenden eines einzelnen geeigneten Prozesses, auch wenn die App nach dem Schließen im Infobereich bleibt. **Nicht gespeicherte Änderungen können verloren gehen und aktive Sitzungen abbrechen.** Prüfe in der separaten Warnmeldung den Dateinamen, die PID und den Pfad. Brich bei Zweifeln ab. RiverCheck beendet keine Prozesse automatisch und wählt keine ganzen Gruppen oder Prozessbäume aus.
- Nach deiner Bestätigung prüft RiverCheck erneut die PID, die Startzeit, den Pfad, den Fensterstatus, das Benutzerkonto und die Berechtigungen. Anschließend prüft es das Ergebnis. Andere Prozesse können weiterlaufen oder neu starten. Wähle bei mehreren Kandidaten die gewünschte PID unter **Prozesse** oder beende die App über ihr eigenes Menü.
- Geschützt sind kritische Prozesse, Systemprozesse, Prozesse mit erhöhten Rechten oder anderer Benutzer, erkannte Pokerclients und VPNs sowie RiverCheck selbst.
- **Installierte Apps** öffnet die Windows-Einstellungen. Dort entscheidest du, was du deinstallierst. RiverCheck entfernt keine Dateien.
- **Tab schließen** gilt für einen einzelnen Tab. Speichere deine Arbeit, klicke auf **Tab-Titel prüfen**, wähle den Tab und bestätige das Schließen. Über die Windows-Schnittstelle für Barrierefreiheit prüft RiverCheck erneut den Browserprozess, das Fenster, die Identität des Tabs, den genauen Titel und die eindeutige Schaltfläche zum Schließen. Seiteninhalte werden nicht gelesen.
- Der letzte Tab eines Fensters bleibt offen. Das gilt auch, wenn sich Ziel oder Bedienelemente geändert haben, mehrdeutig oder nicht verfügbar sind. RiverCheck verwendet keine Tastenkürzel und schließt auch nicht ersatzweise den Browser. Prüfe das aktualisierte Ergebnis und schließe den Tab bei Bedarf selbst.
- **RiverCheck Tabs** kann nach einer eigenen Prüfung einen geeigneten Hintergrund-Tab schließen. Klappe den Dienst auf, prüfe die Fenster- und Tabnummer, wähle **Schließen…** und bestätige. Die Erweiterung lässt aktive, angeheftete und andere [geschützte Tabs](extension/README.de.md#einen-tab-schließen) offen.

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
.\scripts\Package.ps1 -Version 1.0.0-rc.3
```

Die EXE-Datei liegt anschließend unter `bin`, die Archive unter `bin\release`. Weitere Hinweise findest du in den Anleitungen für [manuelle Tests](docs/testing.md) und zum [Signieren der Anwendung](docs/signing.md).
