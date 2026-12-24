using System.IO;

namespace Ultron.Desktop.Services;

public sealed class StorageOverviewService
{
    private readonly string _dataDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ULTRON AI");

    public StorageOverview Measure()
    {
        var application = MeasureDirectory(AppContext.BaseDirectory);
        var voice = MeasureDirectory(Path.Combine(_dataDirectory, "Speech"));
        var cache = MeasureDirectory(Path.Combine(_dataDirectory, "Cache"));
        var models = MeasureDirectory(Path.Combine(_dataDirectory, "Models"));
        var data = MeasureDirectFiles(_dataDirectory);
        var total = application + voice + cache + models + data;
        return new StorageOverview(application, voice, cache, data, models, total);
    }

    private static long MeasureDirectory(string path) =>
        Directory.Exists(path)
            ? Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories)
                .Sum(file => new FileInfo(file).Length)
            : 0;

    private static long MeasureDirectFiles(string path) =>
        Directory.Exists(path)
            ? Directory.EnumerateFiles(path, "*", SearchOption.TopDirectoryOnly)
                .Sum(file => new FileInfo(file).Length)
            : 0;
}

public sealed record StorageOverview(
    long ApplicationBytes,
    long VoiceBytes,
    long CacheBytes,
    long DataBytes,
    long ModelBytes,
    long TotalBytes)
{
    public static string Format(long bytes) => bytes < 1024 * 1024
        ? $"{bytes / 1024d:0.0} KB"
        : $"{bytes / 1024d / 1024d:0.00} MB";
}
