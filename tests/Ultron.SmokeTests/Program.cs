using Ultron.Core.Services;

var directory = Path.Combine(Path.GetTempPath(), $"ultron-smoke-{Guid.NewGuid():N}");
var filePath = Path.Combine(directory, "tasks.json");

try
{
    var store = new TaskStore(filePath);
    if ((await store.GetAllAsync()).Count != 0)
    {
        throw new InvalidOperationException("Ein neuer Speicher muss leer sein.");
    }

    var task = await store.AddAsync("  Projekt starten  ");
    var loaded = await new TaskStore(filePath).GetAllAsync();
    if (loaded.Count != 1 || loaded[0].Title != "Projekt starten")
    {
        throw new InvalidOperationException("Die Aufgabe wurde nicht korrekt gespeichert und geladen.");
    }

    if (!await store.SetCompletedAsync(task.Id, true)
        || (await store.GetAllAsync()).Single().IsCompleted is false)
    {
        throw new InvalidOperationException("Der Aufgabenstatus wurde nicht korrekt aktualisiert.");
    }

    if (await store.SetCompletedAsync(Guid.NewGuid(), true))
    {
        throw new InvalidOperationException("Eine unbekannte Aufgabe darf nicht geändert werden.");
    }

    try
    {
        await store.AddAsync("  ");
        throw new InvalidOperationException("Leere Aufgaben müssen abgelehnt werden.");
    }
    catch (ArgumentException)
    {
    }

    Console.WriteLine("ULTRON smoke tests passed.");
}
finally
{
    if (Directory.Exists(directory))
    {
        Directory.Delete(directory, recursive: true);
    }
}
