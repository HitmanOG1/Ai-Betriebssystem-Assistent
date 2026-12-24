namespace Ultron.Core.Models;

public sealed record TaskItem(
    Guid Id,
    string Title,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DueAt,
    bool IsCompleted);
