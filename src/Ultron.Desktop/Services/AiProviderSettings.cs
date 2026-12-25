namespace Ultron.Desktop.Services;

public sealed record AiProviderSettings(
    string Provider,
    string Model,
    string OllamaEndpoint)
{
    public static AiProviderSettings Default { get; } = new(
        "OpenAI",
        "gpt-4o-mini",
        "http://localhost:11434");
}
