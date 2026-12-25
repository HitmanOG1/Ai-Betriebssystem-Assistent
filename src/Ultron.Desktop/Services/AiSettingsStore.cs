using System.IO;
using System.Text.Json;

namespace Ultron.Desktop.Services;

public sealed class AiSettingsStore
{
    private readonly string _filePath;

    public AiSettingsStore()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ULTRON AI",
            "ai-settings.json"))
    {
    }

    internal AiSettingsStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
    }

    public AiProviderSettings Load()
    {
        if (!File.Exists(_filePath))
        {
            return AiProviderSettings.Default;
        }

        return JsonSerializer.Deserialize<AiProviderSettings>(File.ReadAllText(_filePath))
            ?? throw new InvalidDataException("Die gespeicherten KI-Einstellungen sind leer oder beschädigt.");
    }

    public void Save(AiProviderSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
        var temporaryPath = _filePath + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(settings));
        File.Move(temporaryPath, _filePath, overwrite: true);
    }
}
