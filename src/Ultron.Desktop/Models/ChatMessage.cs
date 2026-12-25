namespace Ultron.Desktop.Models;

public sealed record ChatMessage(string Role, string Content, DateTime CreatedAt)
{
    public string DisplayRole => Role == "user" ? "DU" : "ULTRON";
}
