using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Ultron.Core.Models;
using Ultron.Core.Services;
using Ultron.Desktop.Commands;
using Ultron.Desktop.Services;

namespace Ultron.Desktop.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private static readonly string[] NavigationItems =
    [
        "Dashboard", "KI-Chat", "Sprachsteuerung", "Programme", "Spiele",
        "E-Mails", "Kalender", "Aufgaben", "Erinnerungen", "Dateien",
        "Browser", "Recherche", "Wissenszentrale", "Automatisierungen",
        "Smart Home", "Systemsteuerung", "Gedächtnis", "Komponenten", "Plugins",
        "Integrationen", "Einstellungen"
    ];

    private readonly TaskStore _taskStore = new();
    private readonly SystemMetricsService _metrics = new();
    private readonly StorageOverviewService _storage = new();
    private readonly DispatcherTimer _timer;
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

    public MainViewModel()
    {
        Navigation = new ObservableCollection<string>(NavigationItems);
        Tasks = [];
        NavigateCommand = new RelayCommand(value =>
        {
            if (value is string section && Navigation.Contains(section))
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
        ClearCacheCommand = new RelayCommand(_ => ClearCache());
        RefreshStorageCommand = new RelayCommand(_ => RefreshStorage());
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _timer.Tick += (_, _) => RefreshSystemStatus();
        _timer.Start();
        RefreshSystemStatus();
        RefreshStorage();
        _ = LoadTasksAsync();
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public ObservableCollection<string> Navigation { get; }
    public ObservableCollection<TaskItem> Tasks { get; }
    public ICommand NavigateCommand { get; }
    public ICommand AddTaskCommand { get; }
    public ICommand ToggleTaskCommand { get; }
    public ICommand OpenBrowserCommand { get; }
    public ICommand OpenDocumentsCommand { get; }
    public ICommand ClearCacheCommand { get; }
    public ICommand RefreshStorageCommand { get; }

    public string SelectedSection
    {
        get => _selectedSection;
        set => SetField(ref _selectedSection, value);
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
    public bool IsDashboard => SelectedSection == "Dashboard";
    public bool IsTasks => SelectedSection == "Aufgaben";
    public bool IsSettings => SelectedSection == "Einstellungen";
    public bool IsComponents => SelectedSection == "Komponenten";
    public bool IsPlaceholder => !IsDashboard && !IsTasks && !IsSettings && !IsComponents;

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
            Application.Current.Dispatcher.Invoke(() =>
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
            OnPropertyChanged(nameof(IsTasks));
            OnPropertyChanged(nameof(IsSettings));
            OnPropertyChanged(nameof(IsComponents));
            OnPropertyChanged(nameof(IsPlaceholder));
        }

        return true;
    }

    private void OnPropertyChanged(string? propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
