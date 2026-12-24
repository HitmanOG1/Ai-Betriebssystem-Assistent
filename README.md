# ULTRON AI

Schlanke, deutschsprachige Windows-Desktop-App als lokale Basis für einen modularen persönlichen Assistenten. Die Anwendung und ihre Aufgabenverwaltung benötigen keine KI-API, Cloudverbindung oder großen Modelldownloads.

## Projektstand

**Phase 1 – Grundgerüst:** WPF-Oberfläche im dunklen ULTRON-Design, Navigation für die geplanten Module, Windows-Systemstatus (CPU/RAM), lokale Aufgabenverwaltung mit atomarer JSON-Speicherung, Speicherübersicht, sichere Cache-Löschung und ein einfacher Starter für den Standardbrowser und den Dokumente-Ordner.

Nicht vorhandene Funktionen werden in der Oberfläche als **„Noch nicht implementiert“** angezeigt. Sprachsteuerung, Wake Word, KI-Anbieter, Tray/Autostart, Integrationen, Installer und die übrigen Module sind noch nicht umgesetzt. Insbesondere lauscht ULTRON nicht im Hintergrund und überträgt keine Audiodaten.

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

Es werden keine NuGet-Abhängigkeiten, Modelle, Audioressourcen oder externen Komponenten mitgeliefert. Der frameworkabhängige Windows-x64-Publish umfasst hier rund 272 KB; das ist nur der ULTRON-Anwendungspayload, nicht die .NET Desktop Runtime. Die Größe eines vollständigen Installers wurde nicht gemessen, da Inno Setup und ein Windows-System in dieser Umgebung nicht verfügbar sind.

## Roadmap

1. Plattformunabhängiger Kern, Aufgabenpersistenz, Windows-Dashboard.
2. Tray, Autostart und kontrollierte Programmverwaltung.
3. Lokale Spracheingabe, konfigurierbares Wake Word, Windows-TTS und optionale KI-Adapter.
4. Einstellungen und freigabebasierte Integrationen, danach schrittweise Produktivitätsmodule.
5. Speicherübersicht, Windows-Installer, gezielte Tests und tatsächliche Release-Größenmessung.

## Windows-Veröffentlichung

`scripts/publish-windows.ps1` erstellt einen frameworkabhängigen x64-Release unter `artifacts/publish`. Für einen Installer kann danach `installer/ULTRON.iss` mit Inno Setup kompiliert werden. Auf dem Ziel-PC wird das .NET-10-Desktop-Runtime benötigt. Installer-Erstellung und Windows-Runtime wurden in der aktuellen Linux-Umgebung noch nicht ausgeführt.
