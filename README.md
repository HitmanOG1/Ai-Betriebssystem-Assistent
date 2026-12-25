# Ai-Betriebssystem-Assistent
## ULTRON AI

Schlanke, deutschsprachige Windows-Desktop-App als lokale Basis für einen modularen persönlichen Assistenten. Die Anwendung und ihre Aufgabenverwaltung benötigen keine KI-API, Cloudverbindung oder großen Modelldownloads.

## Windows-Download

Der Windows-Installer [ULTRON-AI-Setup.exe herunterladen](https://github.com/HitmanOG1/Ai-Betriebssystem-Assistent/releases/download/v0.3.0-preview.1/ULTRON-AI-Setup.exe) installiert ULTRON ohne Administratorrechte unter `%LOCALAPPDATA%\Programs\ULTRON AI`. Er legt einen Startmenüeintrag und optional ein Desktop-Symbol mit eigenem ULTRON-Symbol an; die Anwendung enthält die .NET-Laufzeit.

Der animierte ULTRON-Kern bleibt unten rechts auf dem Desktop sichtbar, auch wenn du das Hauptfenster schließt. Der grüne Punkt und „LOKAL BEREIT“ zeigen an, dass die App läuft – **nicht**, dass ein KI- oder Sprachdienst verbunden ist. Ein Klick öffnet die App. Das Tray-Menü bietet Öffnen und Beenden. Den Windows-Autostart kannst du in **Einstellungen** aktivieren; der Start erfolgt dann im Hintergrund. Der Installer löscht beim Deinstallieren keine Aufgaben oder persönlichen Einstellungen.

## Projektstand

Verfügbar sind das deutschsprachige Dashboard mit CPU-/RAM-Anzeige, lokale Aufgaben, Speicherübersicht, Cache-Löschung, Standardbrowser-/Dokumente-Aktionen, ein manuell aktivierter lokaler Mikrofonpegel-Test, ein echter Text-Chat über OpenAI oder Ollama, Traybetrieb und optionaler Windows-Autostart. Das Navigationsmenü zeigt für jedes weitere Modul konkret den aktuellen Stand und notwendige Einrichtung, statt eine nicht vorhandene Funktion als verfügbar auszugeben.

### KI-Schlüssel und Chat

Öffne **Einstellungen → KI-Verbindung**. Wähle OpenAI oder Ollama, trage Modellname und gegebenenfalls Ollama-Adresse ein, speichere die Verbindung und nutze „Verbindung testen“. Für OpenAI fügst du den Schlüssel im Passwortfeld ein und klickst **„Schlüssel sicher speichern“**. Er wird ausschließlich im Windows-Anmeldeinformationsspeicher abgelegt, nicht in ULTRON-Dateien. Im **KI-Chat** sendest du Text an den ausgewählten Anbieter. ULTRON überträgt höchstens die letzten 12 Nachrichten mit maximal 3.000 Zeichen je Nachricht und begrenzt Antworten auf 1.024 Tokens. Eine Verbindung wird erst nach deiner Einrichtung und einer Chat-Anfrage hergestellt. OpenAI kann nutzungsabhängige Kosten verursachen; Preise und Limits legt OpenAI fest. Ollama erfordert eine eigene Installation und ein bereits heruntergeladenes Modell; ULTRON lädt keine Modelle automatisch.

Das Mikrofon wird im Leerlauf nicht überwacht. Der manuelle Pegeltest misst lokal und nimmt kein Audio auf; er ist **keine Spracherkennung**. Wake Word, Sprach-zu-Text, Windows-TTS, ElevenLabs, OAuth für E-Mail/Kalender und weitere Integrationen sind noch nicht verfügbar. Die Modulseiten benennen fehlende Dienste und führen keine simulierten Aktionen aus.

## Oberfläche und Medien

Der animierte Orb, das mehrstufige Windows-Symbol und die Menü-Icons verwenden eigens erstellte Vektorgrafiken und Schriftzeichen. Sie übernehmen weder Filmaufnahmen noch geschützte Ultron-/JARVIS-Figuren oder -Assets.

## Voraussetzungen und Build

- Windows 10/11 für die Desktop-App
- .NET 10 SDK und .NET 10 Desktop Runtime

```powershell
dotnet build ULTRON.sln -c Release
dotnet run --project tests/Ultron.SmokeTests -c Release
dotnet run --project tests/Ultron.WindowsSmokeTests -c Release
```

Der Core-Smoke-Test läuft plattformübergreifend. Der Windows-Smoke-Test prüft auf Windows den Anmeldeinformationsspeicher, Ollama-Chat, Kontextlimits und das Ablehnen unverschlüsselter Verbindungen zu entfernten Hosts.

## Datenspeicherung

Aufgaben liegen in `%LOCALAPPDATA%\ULTRON AI\tasks.json`. KI-Anbieter, Modell und Ollama-Adresse liegen in `ai-settings.json`; API-Schlüssel werden **nicht** in dieser Datei gespeichert, sondern über die Windows-Anmeldeinformationsverwaltung geschützt. Der Chatverlauf bleibt im Arbeitsspeicher und wird nicht dauerhaft gespeichert. Der Cache wird nicht automatisch erstellt oder geleert; die Cache-Löschfunktion greift ausschließlich auf `%LOCALAPPDATA%\ULTRON AI\Cache` zu.

## Speicher

Es werden keine zusätzlichen NuGet-Pakete, Modelle, Audioaufzeichnungen oder externen Komponenten benötigt. Die selbstenthaltende EXE bündelt die .NET-Runtime; ihre tatsächliche Größe wird vom Windows-Release-Build ermittelt und im GitHub-Actions-Lauf protokolliert.

## Roadmap

1. **Verfügbar:** Windows-Dashboard, lokale Aufgaben, Speicherübersicht, Tray-Orb, eigener Programm-/Tray-Icon, Autostart und OpenAI-/Ollama-Text-Chat.
2. **Als nächste Produktstufen:** geprüfter Startmenü-Programmmanager, Dateisuche und lokale Erinnerungen.
3. **Optionale Integrationen:** Sprach-zu-Text/Wake Word/TTS sowie OAuth für E-Mail und Kalender. Diese benötigen separate Implementierungen, Berechtigungen und teilweise zusätzliche Komponenten.
4. **Später:** Automatisierungen, Wissensdatenbank, Smart Home, Drittanbieter-Plugins und Installer-Updates.

## Windows-Veröffentlichung

Auf Windows erzeugt `scripts/publish-windows.ps1` die selbstenthaltende x64-Anwendung und `artifacts/installer/ULTRON-AI-Setup.exe`. Das Symbol kann mit `python scripts/create-app-icon.py` reproduziert werden. Für den Installer werden .NET 10 SDK und Inno Setup 6 benötigt. Der CI-Workflow baut, installiert, startet im Hintergrund und deinstalliert das Setup testweise.
