using System.Text.Json;
using Ultron.Core.Models;

namespace Ultron.Core.Services;

public sealed class TaskStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _filePath;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public TaskStore(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ULTRON AI",
            "tasks.json");
    }

    public async Task<IReadOnlyList<TaskItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(_filePath))
            {
                return [];
            }

            await using var stream = File.OpenRead(_filePath);
            return await JsonSerializer.DeserializeAsync<List<TaskItem>>(stream, JsonOptions, cancellationToken)
                ?? [];
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<TaskItem> AddAsync(
        string title,
        DateTimeOffset? dueAt = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        await _gate.WaitAsync(cancellationToken);
        try
        {
            var tasks = await ReadAllUnsafeAsync(cancellationToken);
            var task = new TaskItem(Guid.NewGuid(), title.Trim(), DateTimeOffset.UtcNow, dueAt, false);
            tasks.Add(task);
            await SaveUnsafeAsync(tasks, cancellationToken);
            return task;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> SetCompletedAsync(
        Guid id,
        bool isCompleted,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var tasks = await ReadAllUnsafeAsync(cancellationToken);
            var index = tasks.FindIndex(task => task.Id == id);
            if (index < 0)
            {
                return false;
            }

            tasks[index] = tasks[index] with { IsCompleted = isCompleted };
            await SaveUnsafeAsync(tasks, cancellationToken);
            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<List<TaskItem>> ReadAllUnsafeAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
        {
            return [];
        }

        await using var stream = File.OpenRead(_filePath);
        return await JsonSerializer.DeserializeAsync<List<TaskItem>>(stream, JsonOptions, cancellationToken)
            ?? [];
    }

    private async Task SaveUnsafeAsync(List<TaskItem> tasks, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_filePath)
            ?? throw new InvalidOperationException("Der Speicherpfad enthält keinen Ordner.");
        Directory.CreateDirectory(directory);
        var temporaryPath = $"{_filePath}.{Guid.NewGuid():N}.tmp";

        try
        {
            await using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                4096,
                FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await JsonSerializer.SerializeAsync(stream, tasks, JsonOptions, cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }

            File.Move(temporaryPath, _filePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }
}
