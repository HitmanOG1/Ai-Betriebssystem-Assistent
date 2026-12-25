using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Ultron.Core.Models;
using Ultron.Core.Services;
using Ultron.Desktop.Commands;
using Ultron.Desktop.Models;
using Ultron.Desktop.Services;

namespace Ultron.Desktop.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged, IDisposable
{
    private static readonly double[] MicBarWeights = [0.3, 0.48, 0.72, 0.9, 1, 0.81, 0.6, 0.42, 0.25];
    private static readonly NavigationItem[] NavigationItems =
    [
        new("Dashboard", "\uE80F"),
        new("KI-Chat", "\uE8BD"),
        new("Sprachsteuerung", "\uE720"),
        new("Programme", "\uE71D"),
        new("Spiele", "\uE7FC"),
        new("E-Mails", "\uE715"),
        new("Kalender", "\uE787"),
        new("Aufgaben", "\uE73A"),
        new("Erinnerungen", "\uE823"),
        new("Dateien", "\uE8A5"),
        new("Browser", "\uE774"),
        new("Recherche", "\uE721"),
        new("Wissenszentrale", "\uE8A5"),
        new("Automatisierungen", "\uE7C1"),
        new("Smart Home", "\uE7F4"),
        new("Systemsteuerung", "\uE713"),
        new("Gedächtnis", "\uE8D2"),
        new("Komponenten", "\uE8B7"),
        new("Plugins", "\uE71C"),
        new("Integrationen", "\uE774"),
        new("Einstellungen", "\uE713")
    ];
    private static readonly IReadOnlyDictionary<string, ModuleOverview> ModuleOverviews =
        new Dictionary<string, ModuleOverview>(StringComparer.Ordinal)
        {
            ["Sprachsteuerung"] = new("Teilweise verfügbar", "Der Mikrofon-Pegeltest arbeitet lokal und startet erst nach einem Klick. Spracherkennung, Wake Word und Sprachausgabe sind nicht angeschlossen.", "Mikrofon testen oder Windows-Soundeinstellungen öffnen."),
            ["Programme"] = new("Noch nicht verbunden", "ULTRON öffnet noch keine beliebigen Programme. Es gibt aktuell keinen geprüften Anwendungskatalog oder Alias-Manager.", "Keine unbekannten Programme werden automatisch gestartet."),
            ["Spiele"] = new("Noch nicht verbunden", "Steam-, Epic-, Xbox- und Minecraft-Bibliotheken sind nicht angebunden. Es werden keine Spiele vorgetäuscht oder automatisch installiert.", "Eine Spieleintegration benötigt eine eigene, sichere Einrichtung."),
            ["E-Mails"] = new("Kontoverbindung nötig", "Gmail und Outlook sind noch nicht per OAuth verbunden. ULTRON liest oder versendet keine Nachrichten.", "Nachrichtenversand müsste immer ausdrücklich bestätigt werden."),
            ["Kalender"] = new("Kontoverbindung nötig", "Google Calendar und Outlook Calendar sind noch nicht verbunden. Es werden keine Termine abgerufen oder verändert.", "Verbindliche Terminänderungen sind nicht eingerichtet."),
            ["Erinnerungen"] = new("Grundfunktion verfügbar", "Einfache Aufgaben lassen sich lokal speichern und abhaken. Zeitgesteuerte Erinnerungen und Windows-Benachrichtigungen sind noch nicht eingerichtet.", "Aufgaben unter „Aufgaben“ verwalten."),
            ["Dateien"] = new("Grundfunktion verfügbar", "ULTRON kann den Windows-Dokumente-Ordner öffnen. Dateisuche, PDF-Analyse und Dokumentenzusammenfassungen sind noch nicht eingerichtet.", "Dateien werden nicht gelöscht oder überschrieben."),
            ["Browser"] = new("Grundfunktion verfügbar", "ULTRON kann deinen Standardbrowser öffnen. Automatisierte Browsersteuerung und Webseitenanalyse sind noch nicht angeschlossen.", "Für Antworten kannst du den Text-Chat einrichten."),
            ["Recherche"] = new("KI-Chat verfügbar", "Der Text-Chat kann mit OpenAI oder einem lokalen Ollama-Server arbeiten. Internetrecherche und automatische Quellenprüfung sind noch nicht angebunden.", "KI-Verbindung unter „Einstellungen“ einrichten."),
            ["Wissenszentrale"] = new("Noch nicht eingerichtet", "Eine durchsuchbare lokale Wissensdatenbank, Notizen und Dokumentenindexierung sind noch nicht verfügbar.", "Aufgaben werden separat lokal gespeichert."),
            ["Automatisierungen"] = new("Noch nicht eingerichtet", "Es gibt noch keinen Workflow-Editor oder Hintergrund-Trigger. Es werden keine Automatisierungen stillschweigend ausgeführt.", "Kritische Aktionen sind damit derzeit nicht automatisiert."),
            ["Smart Home"] = new("Verbindung nötig", "Home Assistant ist noch nicht verbunden; ULTRON kann derzeit keine Smart-Home-Geräte steuern.", "Ohne eingerichteten Endpunkt und Freigabe wird kein Gerät angesprochen."),
            ["Systemsteuerung"] = new("Grundfunktion verfügbar", "Windows-Soundeinstellungen lassen sich öffnen. Weitere Windows-Steuerung ist nicht eingerichtet.", "Es werden keine administrativen Befehle ausgeführt."),
            ["Gedächtnis"] = new("Begrenzte lokale Speicherung", "Lokale Aufgaben bleiben auf diesem Gerät gespeichert. Gesprächsverläufe werden nicht dauerhaft gespeichert; ein bearbeitbares Langzeitgedächtnis gibt es noch nicht.", "API-Schlüssel liegen getrennt im Windows-Anmeldeinformationsspeicher."),
            ["Integrationen"] = new("Verbindungsübersicht", "OpenAI und Ollama können unter „Einstellungen“ eingerichtet werden. E-Mail, Kalender und Smart Home benötigen jeweils weitere Kontoverbindungen.", "Es werden keine Konten ohne deine Einrichtung verbunden.")
        };

    private readonly TaskStore _taskStore = new();
    private readonly SystemMetricsService _metrics = new();
    private readonly StorageOverviewService _storage = new();
    private readonly WindowsStartupService _startup = new();
    private readonly WindowsCredentialStore _credentials = new();
    private readonly AiSettingsStore _aiSettingsStore = new();
    private readonly AiChatService _aiChatService;
    private readonly DispatcherTimer _timer;
    private readonly DispatcherTimer _microphoneTimer;
    private CoreAudioInputMeter? _microphone;
    private string _selectedSection = "Dashboard";
    private string _newTaskTitle = "";
    private string _statusMessage = "Lokaler Modus aktiv. Keine externe KI-Verbindung eingerichtet.";
    private string _memoryLabel = "Wird ermittelt …";
    private string _cpuLabel = "Wird ermittelt …";
    private string _clockLabel = DateTime.Now.ToString("HH:mm");
    private string _applicationSize = "Nicht gemessen";
    private string _voiceSize = "Nicht gemessen";
    private string _cacheSize = "Nicht gemessen";
    private string _dataSize = "Nicht gemessen";
    private string _modelSize = "Nicht gemessen";
    private string _totalSize = "Nicht gemessen";
    private string _microphoneState = "Mikrofon aus";
    private string _microphoneButtonLabel = "Mikrofon testen";
    private string _selectedProvider = AiProviderSettings.Default.Provider;
    private string _aiModel = AiProviderSettings.Default.Model;
    private string _ollamaEndpoint = AiProviderSettings.Default.OllamaEndpoint;
    private string _aiConnectionStatus = "Noch nicht verbunden";
    private string _newChatMessage = "";
    private double _microphoneLevel;
    private bool _startWithWindows;
    private bool _hasOpenAiApiKey;
    private bool _isAiBusy;

    public MainViewModel()
    {
        _aiChatService = new AiChatService(_credentials);
        try
        {
            var settings = _aiSettingsStore.Load();
            _selectedProvider = settings.Provider;
            _aiModel = settings.Model;
            _ollamaEndpoint = settings.OllamaEndpoint;
            _hasOpenAiApiKey = _aiChatService.HasOpenAiApiKey;
            _aiConnectionStatus = _selectedProvider == "Ollama"
                ? "Ollama · Verbindung noch nicht getestet"
                : _hasOpenAiApiKey ? "OpenAI · Schlüssel sicher gespeichert" : "OpenAI · API-Schlüssel fehlt";
        }
        catch (Exception exception)
        {
            _aiConnectionStatus = $"KI-Einstellungen konnten nicht geladen werden: {exception.Message}";
        }

        _startWithWindows = _startup.IsEnabled;
        Navigation = new ObservableCollection<NavigationItem>(NavigationItems);
        Tasks = [];
        ChatMessages = [];
        ChatMessages.Add(new ChatMessage(
            "assistant",
            "Ich bin ULTRON. Text-Chat ist verfügbar, sobald du OpenAI verbindest oder Ollama lokal startest. Spracheingabe ist noch nicht eingerichtet.",
            DateTime.Now));
        Providers = ["OpenAI", "Ollama"];
        AvailableTools =
        [
            new("Lokale Aufgaben", "Aufgaben erstellen, anzeigen und abhaken.", "Bereit"),
            new("Systemstatus", "CPU- und Arbeitsspeicherübersicht im Dashboard.", "Bereit"),
            new("Browser & Dokumente", "Standardbrowser und Dokumente-Ordner öffnen.", "Bereit"),
            new("Mikrofon-Pegel", "Lokaler Pegeltest nach manuellem Start; keine Audioaufnahme.", "Bereit"),
            new("OpenAI-Chat", "Deutscher Text-Chat mit eigenem API-Schlüssel.", _hasOpenAiApiKey ? "Schlüssel gespeichert" : "Schlüssel erforderlich"),
            new("Ollama-Chat", "Lokaler Text-Chat; Ollama und ein Modell müssen installiert sein.", "Optional · lokal"),
        ];
        MicrophoneBars = new ObservableCollection<double>(MicBarWeights.Select(_ => 3d));
        NavigateCommand = new RelayCommand(value =>
        {
            if (value is NavigationItem item)
            {
                SelectedSection = item.Title;
            }
            else if (value is string section && Navigation.Any(item => item.Title == section))
            {
                SelectedSection = section;
            }
        });
        AddTaskCommand = new RelayCommand(async _ => await AddTaskAsync(), _ => !string.IsNullOrWhiteSpace(NewTaskTitle));
        ToggleTaskCommand = new RelayCommand(async value =>
        {
            if (value is TaskItem task)
            {
                await ToggleTaskAsync(task);
            }
        });
        OpenBrowserCommand = new RelayCommand(_ => OpenBrowser());
        OpenDocumentsCommand = new RelayCommand(_ => OpenKnownFolder(Environment.SpecialFolder.MyDocuments));
        OpenSoundSettingsCommand = new RelayCommand(_ => OpenWindowsSoundSettings());
        ClearCacheCommand = new RelayCommand(_ => ClearCache());
        RefreshStorageCommand = new RelayCommand(_ => RefreshStorage());
        ToggleMicrophoneCommand = new RelayCommand(_ => ToggleMicrophoneMonitoring());
        TestAiConnectionCommand = new RelayCommand(async _ => await TestAiConnectionAsync(), _ => !IsAiBusy);
        SendChatCommand = new RelayCommand(async _ => await SendChatAsync(), _ => !IsAiBusy && !string.IsNullOrWhiteSpace(NewChatMessage));
        ClearOpenAiApiKeyCommand = new RelayCommand(_ => ClearOpenAiApiKey());
        ClearChatCommand = new RelayCommand(_ => ClearChat(), _ => !IsAiBusy);
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _timer.Tick += (_, _) => RefreshSystemStatus();
        _timer.Start();
        _microphoneTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
        _microphoneTimer.Tick += (_, _) => SampleMicrophone();
        RefreshSystemStatus();
        RefreshStorage();
        _ = LoadTasksAsync();
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public ObservableCollection<NavigationItem> Navigation { get; }
    public ObservableCollection<TaskItem> Tasks { get; }
    public ObservableCollection<double> MicrophoneBars { get; }
    public ObservableCollection<ChatMessage> ChatMessages { get; }
    public ObservableCollection<string> Providers { get; }
    public ObservableCollection<AvailableTool> AvailableTools { get; }
    public ICommand NavigateCommand { get; }
    public ICommand AddTaskCommand { get; }
    public ICommand ToggleTaskCommand { get; }
    public ICommand OpenBrowserCommand { get; }
    public ICommand OpenDocumentsCommand { get; }
    public ICommand OpenSoundSettingsCommand { get; }
    public ICommand ClearCacheCommand { get; }
    public ICommand RefreshStorageCommand { get; }
    public ICommand ToggleMicrophoneCommand { get; }
    public ICommand TestAiConnectionCommand { get; }
    public ICommand SendChatCommand { get; }
    public ICommand ClearOpenAiApiKeyCommand { get; }
    public ICommand ClearChatCommand { get; }

    public string SelectedSection
    {
        get => _selectedSection;
        set
        {
            if (SetField(ref _selectedSection, value))
            {
                foreach (var item in Navigation)
                {
                    item.IsSelected = item.Title == value;
                }
            }
        }
    }

    public string NewTaskTitle
    {
        get => _newTaskTitle;
        set
        {
            if (SetField(ref _newTaskTitle, value) && AddTaskCommand is RelayCommand command)
            {
                command.NotifyCanExecuteChanged();
            }
        }
    }

    public string StatusMessage { get => _statusMessage; private set => SetField(ref _statusMessage, value); }
    public string MemoryLabel { get => _memoryLabel; private set => SetField(ref _memoryLabel, value); }
    public string CpuLabel { get => _cpuLabel; private set => SetField(ref _cpuLabel, value); }
    public string ClockLabel { get => _clockLabel; private set => SetField(ref _clockLabel, value); }
    public string ApplicationSize { get => _applicationSize; private set => SetField(ref _applicationSize, value); }
    public string VoiceSize { get => _voiceSize; private set => SetField(ref _voiceSize, value); }
    public string CacheSize { get => _cacheSize; private set => SetField(ref _cacheSize, value); }
    public string DataSize { get => _dataSize; private set => SetField(ref _dataSize, value); }
    public string ModelSize { get => _modelSize; private set => SetField(ref _modelSize, value); }
    public string TotalSize { get => _totalSize; private set => SetField(ref _totalSize, value); }
    public string MicrophoneState { get => _microphoneState; private set => SetField(ref _microphoneState, value); }
    public string MicrophoneButtonLabel { get => _microphoneButtonLabel; private set => SetField(ref _microphoneButtonLabel, value); }
    public string SelectedProvider
    {
        get => _selectedProvider;
        set
        {
            if (SetField(ref _selectedProvider, value))
            {
                AiConnectionStatus = value == "Ollama"
                    ? "Ollama · lokale Verbindung noch nicht getestet"
                    : HasOpenAiApiKey ? "OpenAI · Schlüssel gespeichert, Verbindung noch nicht getestet" : "OpenAI · API-Schlüssel fehlt";
            }
        }
    }
    public string AiModel { get => _aiModel; set => SetField(ref _aiModel, value); }
    public string OllamaEndpoint { get => _ollamaEndpoint; set => SetField(ref _ollamaEndpoint, value); }
    public string AiConnectionStatus { get => _aiConnectionStatus; private set => SetField(ref _aiConnectionStatus, value); }
    public string NewChatMessage
    {
        get => _newChatMessage;
        set
        {
            if (SetField(ref _newChatMessage, value) && SendChatCommand is RelayCommand command)
            {
                command.NotifyCanExecuteChanged();
            }
        }
    }
    public bool HasOpenAiApiKey
    {
        get => _hasOpenAiApiKey;
        private set
        {
            if (SetField(ref _hasOpenAiApiKey, value))
            {
                var tool = AvailableTools.FirstOrDefault(item => item.Name == "OpenAI-Chat");
                if (tool is not null)
                {
                    AvailableTools[AvailableTools.IndexOf(tool)] = tool with
                    {
                        Status = value ? "Schlüssel gespeichert" : "Schlüssel erforderlich"
                    };
                }
            }
        }
    }
    public bool IsAiBusy
    {
        get => _isAiBusy;
        private set
        {
            if (SetField(ref _isAiBusy, value))
            {
                (TestAiConnectionCommand as RelayCommand)?.NotifyCanExecuteChanged();
                (SendChatCommand as RelayCommand)?.NotifyCanExecuteChanged();
                (ClearChatCommand as RelayCommand)?.NotifyCanExecuteChanged();
            }
        }
    }
    public bool StartWithWindows
    {
        get => _startWithWindows;
        set
        {
            if (_startWithWindows == value)
            {
                return;
            }

            try
            {
                _startup.SetEnabled(value);
                _startWithWindows = value;
                StatusMessage = value
                    ? "ULTRON startet künftig bei der Windows-Anmeldung minimiert im Tray."
                    : "Der ULTRON-Autostart wurde deaktiviert.";
            }
            catch (Exception exception)
            {
                StatusMessage = $"Autostart-Einstellung konnte nicht geändert werden: {exception.Message}";
            }

            OnPropertyChanged(nameof(StartWithWindows));
        }
    }
    public double MicrophoneLevel
    {
        get => _microphoneLevel;
        private set
        {
            if (SetField(ref _microphoneLevel, value))
            {
                OnPropertyChanged(nameof(MicrophonePulseScale));
                OnPropertyChanged(nameof(MicrophoneGlowOpacity));
                UpdateMicrophoneBars();
            }
        }
    }
    public double MicrophonePulseScale => 1 + (MicrophoneLevel * 0.38);
    public double MicrophoneGlowOpacity => 0.08 + (MicrophoneLevel * 0.24);
    public bool IsDashboard => SelectedSection == "Dashboard";
    public bool IsChat => SelectedSection == "KI-Chat";
    public bool IsTasks => SelectedSection == "Aufgaben";
    public bool IsSettings => SelectedSection == "Einstellungen";
    public bool IsComponents => SelectedSection == "Komponenten";
    public bool IsPlugins => SelectedSection == "Plugins";
    public bool IsPlaceholder => !IsDashboard && !IsChat && !IsTasks && !IsSettings && !IsComponents && !IsPlugins;
    public bool IsVoiceModule => SelectedSection == "Sprachsteuerung";
    public bool IsBrowserModule => SelectedSection == "Browser";
    public bool IsFilesModule => SelectedSection == "Dateien";
    public bool IsSystemControlModule => SelectedSection == "Systemsteuerung";
    public ModuleOverview? CurrentModuleOverview =>
        ModuleOverviews.TryGetValue(SelectedSection, out var overview)
            ? overview
            : new ModuleOverview("Verbindung oder Einrichtung nötig", "Dieses Modul benötigt noch eine eigene Integration. ULTRON zeigt keine simulierten Funktionen und führt keine Aktion ohne die passende Verbindung aus.", "Einrichtung und Freigaben folgen schrittweise.");

    public bool SaveOpenAiApiKey(string apiKey)
    {
        try
        {
            _credentials.SaveOpenAiApiKey(apiKey);
            HasOpenAiApiKey = true;
            AiConnectionStatus = "API-Schlüssel sicher im Windows-Anmeldeinformationsspeicher abgelegt.";
            return true;
        }
        catch (Exception exception)
        {
            AiConnectionStatus = $"API-Schlüssel konnte nicht gespeichert werden: {exception.Message}";
            return false;
        }
    }

    public bool SaveAiSettings()
    {
        try
        {
            var settings = GetCurrentAiSettings();
            if (!Providers.Contains(settings.Provider))
            {
                throw new InvalidOperationException("Wähle OpenAI oder Ollama als Anbieter.");
            }
            if (string.IsNullOrWhiteSpace(settings.Model) || settings.Model.Length > 128)
            {
                throw new InvalidOperationException("Der Modellname muss zwischen 1 und 128 Zeichen lang sein.");
            }

            _aiSettingsStore.Save(settings);
            SelectedProvider = settings.Provider;
            AiModel = settings.Model;
            OllamaEndpoint = settings.OllamaEndpoint;
            AiConnectionStatus = settings.Provider == "Ollama"
                ? "Ollama-Einstellungen gespeichert. Verbindung jetzt testen."
                : HasOpenAiApiKey
                    ? "OpenAI-Einstellungen gespeichert. Verbindung jetzt testen."
                    : "OpenAI-Einstellungen gespeichert. Hinterlege noch deinen API-Schlüssel.";
            return true;
        }
        catch (Exception exception)
        {
            AiConnectionStatus = $"KI-Einstellungen konnten nicht gespeichert werden: {exception.Message}";
            return false;
        }
    }

    private async Task TestAiConnectionAsync()
    {
        IsAiBusy = true;
        AiConnectionStatus = "Verbindung wird geprüft …";
        try
        {
            if (!SaveAiSettings())
            {
                return;
            }
            var result = await _aiChatService.TestConnectionAsync(GetCurrentAiSettings());
            AiConnectionStatus = result;
        }
        catch (Exception exception)
        {
            AiConnectionStatus = $"Verbindung fehlgeschlagen: {exception.Message}";
        }
        finally
        {
            IsAiBusy = false;
        }
    }

    private async Task SendChatAsync()
    {
        var text = NewChatMessage.Trim();
        if (text.Length == 0)
        {
            return;
        }
        if (text.Length > 6000)
        {
            AiConnectionStatus = "Nachrichten sind auf 6.000 Zeichen begrenzt.";
            return;
        }

        NewChatMessage = "";
        ChatMessages.Add(new ChatMessage("user", text, DateTime.Now));
        IsAiBusy = true;
        AiConnectionStatus = "ULTRON verarbeitet deine Nachricht …";
        try
        {
            if (!SaveAiSettings())
            {
                throw new InvalidOperationException(AiConnectionStatus);
            }
            var settings = GetCurrentAiSettings();
            var reply = await _aiChatService.SendAsync(settings, ChatMessages.ToArray());
            ChatMessages.Add(new ChatMessage("assistant", reply, DateTime.Now));
            AiConnectionStatus = $"{settings.Provider} · {settings.Model}";
        }
        catch (Exception exception)
        {
            var error = $"Verbindung nicht verfügbar: {exception.Message}";
            ChatMessages.Add(new ChatMessage("assistant", error, DateTime.Now));
            AiConnectionStatus = error;
        }
        finally
        {
            IsAiBusy = false;
        }
    }

    private void ClearOpenAiApiKey()
    {
        try
        {
            _credentials.DeleteOpenAiApiKey();
            HasOpenAiApiKey = false;
            AiConnectionStatus = "OpenAI-API-Schlüssel wurde aus dem Windows-Anmeldeinformationsspeicher gelöscht.";
        }
        catch (Exception exception)
        {
            AiConnectionStatus = $"API-Schlüssel konnte nicht gelöscht werden: {exception.Message}";
        }
    }

    private AiProviderSettings GetCurrentAiSettings() =>
        new(SelectedProvider, AiModel, OllamaEndpoint);

    private void ClearChat()
    {
        ChatMessages.Clear();
        ChatMessages.Add(new ChatMessage(
            "assistant",
            "Neuer Chat. Deine Unterhaltung wird nicht dauerhaft gespeichert.",
            DateTime.Now));
    }

    private async Task AddTaskAsync()
    {
        try
        {
            await _taskStore.AddAsync(NewTaskTitle);
            NewTaskTitle = "";
            await LoadTasksAsync();
            StatusMessage = "Aufgabe lokal gespeichert.";
        }
        catch (Exception exception)
        {
            StatusMessage = $"Aufgabe konnte nicht gespeichert werden: {exception.Message}";
        }
    }

    private async Task ToggleTaskAsync(TaskItem task)
    {
        try
        {
            await _taskStore.SetCompletedAsync(task.Id, !task.IsCompleted);
            await LoadTasksAsync();
        }
        catch (Exception exception)
        {
            StatusMessage = $"Aufgabenstatus konnte nicht geändert werden: {exception.Message}";
        }
    }

    private async Task LoadTasksAsync()
    {
        try
        {
            var items = await _taskStore.GetAllAsync();
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                Tasks.Clear();
                foreach (var task in items.OrderBy(item => item.IsCompleted).ThenBy(item => item.CreatedAt))
                {
                    Tasks.Add(task);
                }
            });
        }
        catch (Exception exception)
        {
            StatusMessage = $"Aufgaben konnten nicht geladen werden: {exception.Message}";
        }
    }

    private void RefreshSystemStatus()
    {
        ClockLabel = DateTime.Now.ToString("HH:mm");
        try
        {
            var metrics = _metrics.Read();
            MemoryLabel = $"{metrics.MemoryPercent:0}% · {FormatBytes(metrics.AvailableMemoryBytes)} frei";
            CpuLabel = metrics.CpuPercent is double cpu ? $"{cpu:0}%" : "Messung läuft …";
        }
        catch (Exception exception)
        {
            CpuLabel = "Nicht verfügbar";
            MemoryLabel = exception.Message;
        }
    }

    private void ToggleMicrophoneMonitoring()
    {
        if (_microphone is not null)
        {
            StopMicrophoneMonitoring("Mikrofonpegel-Messung beendet.");
            return;
        }

        try
        {
            _microphone = new CoreAudioInputMeter();
            MicrophoneState = "Windows-Standardmikrofon · lokal";
            MicrophoneButtonLabel = "Mikrofon stoppen";
            StatusMessage = "Mikrofonpegel wird lokal gemessen. Es wird kein Audio aufgenommen oder übertragen.";
            _microphoneTimer.Start();
        }
        catch (Exception exception)
        {
            MicrophoneState = "Mikrofon nicht verfügbar";
            MicrophoneButtonLabel = "Erneut testen";
            StatusMessage = $"Mikrofon konnte nicht aktiviert werden: {exception.Message}";
        }
    }

    private void SampleMicrophone()
    {
        if (_microphone is null)
        {
            return;
        }

        try
        {
            var peak = _microphone.ReadPeak();
            var normalized = Math.Clamp(peak * 3.5, 0, 1);
            MicrophoneLevel = normalized > MicrophoneLevel
                ? normalized
                : MicrophoneLevel * 0.72;
        }
        catch (Exception exception)
        {
            StopMicrophoneMonitoring($"Mikrofon wurde getrennt oder ist nicht verfügbar: {exception.Message}");
        }
    }

    private void UpdateMicrophoneBars()
    {
        for (var index = 0; index < MicBarWeights.Length; index++)
        {
            MicrophoneBars[index] = 3 + (MicrophoneLevel * 25 * MicBarWeights[index]);
        }
    }

    private void StopMicrophoneMonitoring(string statusMessage)
    {
        _microphoneTimer.Stop();
        var microphone = _microphone;
        _microphone = null;
        MicrophoneLevel = 0;
        MicrophoneState = "Mikrofon aus";
        MicrophoneButtonLabel = "Mikrofon testen";

        try
        {
            microphone?.Dispose();
            StatusMessage = statusMessage;
        }
        catch (Exception exception)
        {
            StatusMessage = $"Mikrofon konnte nicht sauber getrennt werden: {exception.Message}";
        }
    }

    public void Dispose()
    {
        _timer.Stop();
        if (_microphone is not null)
        {
            StopMicrophoneMonitoring("ULTRON beendet die Mikrofonpegel-Messung.");
        }
    }

    private void OpenBrowser()
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "https://www.google.com",
                UseShellExecute = true
            });
            StatusMessage = "Der Standardbrowser wurde geöffnet.";
        }
        catch (Exception exception)
        {
            StatusMessage = $"Browser konnte nicht geöffnet werden: {exception.Message}";
        }
    }

    private void OpenKnownFolder(Environment.SpecialFolder folder)
    {
        try
        {
            var path = Environment.GetFolderPath(folder);
            if (string.IsNullOrWhiteSpace(path) || !System.IO.Directory.Exists(path))
            {
                StatusMessage = "Der angeforderte Ordner ist nicht verfügbar.";
                return;
            }

            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
            StatusMessage = "Der Dokumente-Ordner wurde geöffnet.";
        }
        catch (Exception exception)
        {
            StatusMessage = $"Ordner konnte nicht geöffnet werden: {exception.Message}";
        }
    }

    private void OpenWindowsSoundSettings()
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:sound")
            {
                UseShellExecute = true
            });
            StatusMessage = "Windows-Soundeinstellungen geöffnet. ULTRON folgt dem dort gewählten Standardmikrofon.";
        }
        catch (Exception exception)
        {
            StatusMessage = $"Windows-Soundeinstellungen konnten nicht geöffnet werden: {exception.Message}";
        }
    }

    private void ClearCache()
    {
        try
        {
            var cachePath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ULTRON AI",
                "Cache");
            if (System.IO.Directory.Exists(cachePath))
            {
                System.IO.Directory.Delete(cachePath, recursive: true);
            }

            StatusMessage = "ULTRON-Cache geleert. Aufgaben und persönliche Daten bleiben erhalten.";
            RefreshStorage();
        }
        catch (Exception exception)
        {
            StatusMessage = $"Cache konnte nicht geleert werden: {exception.Message}";
        }
    }

    private void RefreshStorage()
    {
        try
        {
            var overview = _storage.Measure();
            ApplicationSize = StorageOverview.Format(overview.ApplicationBytes);
            VoiceSize = StorageOverview.Format(overview.VoiceBytes);
            CacheSize = StorageOverview.Format(overview.CacheBytes);
            DataSize = StorageOverview.Format(overview.DataBytes);
            ModelSize = StorageOverview.Format(overview.ModelBytes);
            TotalSize = StorageOverview.Format(overview.TotalBytes);
        }
        catch (Exception exception)
        {
            StatusMessage = $"Speicherübersicht konnte nicht ermittelt werden: {exception.Message}";
        }
    }

    private static string FormatBytes(ulong bytes) => $"{bytes / 1024d / 1024d / 1024d:0.0} GB";

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        if (propertyName == nameof(SelectedSection))
        {
            OnPropertyChanged(nameof(IsDashboard));
            OnPropertyChanged(nameof(IsChat));
            OnPropertyChanged(nameof(IsTasks));
            OnPropertyChanged(nameof(IsSettings));
            OnPropertyChanged(nameof(IsComponents));
            OnPropertyChanged(nameof(IsPlugins));
            OnPropertyChanged(nameof(IsPlaceholder));
            OnPropertyChanged(nameof(IsVoiceModule));
            OnPropertyChanged(nameof(IsBrowserModule));
            OnPropertyChanged(nameof(IsFilesModule));
            OnPropertyChanged(nameof(IsSystemControlModule));
            OnPropertyChanged(nameof(CurrentModuleOverview));
        }

        return true;
    }

    private void OnPropertyChanged(string? propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public sealed record AvailableTool(string Name, string Description, string Status);
public sealed record ModuleOverview(string Status, string Description, string NextStep);

public sealed class NavigationItem(string title, string glyph) : INotifyPropertyChanged
{
    private bool _isSelected = title == "Dashboard";

    public event PropertyChangedEventHandler? PropertyChanged;
    public string Title { get; } = title;
    public string Glyph { get; } = glyph;
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
            {
                return;
            }

            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }
}
