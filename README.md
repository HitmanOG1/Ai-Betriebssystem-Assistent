# Ai-Betriebssystem-Assistent
## ULTRON AI

Schlanke, deutschsprachige Windows-Desktop-App als lokale Basis für einen modularen persönlichen Assistenten. Die Anwendung und ihre Aufgabenverwaltung benötigen keine KI-API, Cloudverbindung oder großen Modelldownloads.

## Windows-Download

Die eigenständige Windows-x64-EXE wird nach erfolgreichem Windows-Build als einzelner Download unter [GitHub Releases](https://github.com/HitmanOG1/Ai-Betriebssystem-Assistent/releases) bereitgestellt. Sie enthält die benötigte .NET-Runtime und benötigt keine separate .NET-Installation. Herunterladen, entpacken falls vom Browser nötig, und `ULTRON-AI-win-x64.exe` doppelklicken.

## Projektstand

**Phase 1 – Grundgerüst:** WPF-Oberfläche im dunklen ULTRON-Design, Navigation für die geplanten Module, Windows-Systemstatus (CPU/RAM), lokale Aufgabenverwaltung mit atomarer JSON-Speicherung, Speicherübersicht, sichere Cache-Löschung und Starter für Standardbrowser und Dokumente-Ordner. Das schwebende Orb unten rechts zeigt einen echten, lokal gemessenen Pegel des Windows-Standardmikrofons; Gerätewechsel werden während des Tests erkannt. Die Anzeige startet nur nach Klick, stoppt beim Schließen und speichert oder überträgt kein Audio.

Nicht vorhandene Funktionen werden in der Oberfläche als **„Noch nicht implementiert“** angezeigt. Der Pegelmesser ist **keine Spracherkennung**: Sprach-zu-Text, Wake Word, TTS, KI-Anbieter, eine gerätespezifische Auswahl innerhalb von ULTRON, Tray/Autostart, Integrationen, Installer und die übrigen Module sind noch nicht umgesetzt. Die Windows-Soundeinstellungen lassen sich direkt öffnen; beim Pegeltest folgt ULTRON dem dort gesetzten Standardmikrofon. Im Leerlauf wird kein Mikrofon überwacht.

## Oberfläche und Medien

Der ULTRON-Orb, die Ringe und die Pegelanzeige sind eigenständige WPF-Vektorgrafiken, keine kopierten Film-Assets. Ein geprüftes Internetbild konnte während dieser Überarbeitung nicht abgerufen werden: DNS-Auflösung für NASA Images schlug in Shell und Browser fehl (`ERR_NAME_NOT_RESOLVED`). Deshalb ist derzeit kein externes Bild eingebettet; eine ungeprüfte oder möglicherweise geschützte Grafik wird nicht als Bildquelle ausgegeben.

## Voraussetzungen und Build

- Windows 10/11 für die Desktop-App
- .NET 10 SDK und .NET 10 Desktop Runtime

```powershell
dotnet build ULTRON.sln -c Release
dotnet run --project tests/Ultron.SmokeTests -c Release
```

Der Smoke-Test für den plattformneutralen Kern kann auf unterstützten .NET-10-Systemen ausgeführt werden.

## Datenspeicherung

Aufgaben liegen in `%LOCALAPPDATA%\ULTRON AI\tasks.json`. Der Cache wird nicht automatisch erstellt oder geleert; die Cache-Löschfunktion greift ausschließlich auf `%LOCALAPPDATA%\ULTRON AI\Cache` zu. Persönliche Aufgaben werden dabei nicht gelöscht. Die Speicherübersicht misst den Anwendungsordner sowie die vorgesehenen lokalen Ordner für Sprache, Cache und Modelle.

## Speicher

Es werden keine zusätzlichen NuGet-Pakete, Modelle, Audioaufzeichnungen oder externen Komponenten benötigt. Die selbstenthaltende EXE bündelt die .NET-Runtime; ihre tatsächliche Größe wird vom Windows-Release-Build ermittelt und im GitHub-Actions-Lauf protokolliert.

## Roadmap

1. Plattformunabhängiger Kern, Aufgabenpersistenz, Windows-Dashboard.
2. Tray, Autostart und kontrollierte Programmverwaltung.
3. Lokale Spracheingabe, konfigurierbares Wake Word, Windows-TTS und optionale KI-Adapter.
4. Einstellungen und freigabebasierte Integrationen, danach schrittweise Produktivitätsmodule.
5. Speicherübersicht, Windows-Installer, gezielte Tests und tatsächliche Release-Größenmessung.

## Windows-Veröffentlichung

Auf Windows erzeugt `scripts/publish-windows.ps1` eine einzelne, selbstenthaltende x64-EXE unter `artifacts/release`. Versions-Tags `v*` lösen außerdem einen Release-Build auf Windows und das Hochladen dieser EXE zu GitHub Releases aus.
