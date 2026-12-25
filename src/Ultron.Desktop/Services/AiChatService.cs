using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ultron.Desktop.Models;

namespace Ultron.Desktop.Services;

public sealed class AiChatService
{
    private const int MaxContextMessages = 12;
    private const int MaxContextMessageCharacters = 3000;
    private const int MaxCompletionTokens = 1024;
    private readonly HttpClient _httpClient;
    private readonly WindowsCredentialStore _credentials;

    public AiChatService(WindowsCredentialStore credentials)
        : this(credentials, new HttpClient { Timeout = TimeSpan.FromSeconds(60) })
    {
    }

    internal AiChatService(WindowsCredentialStore credentials, HttpClient httpClient)
    {
        _credentials = credentials;
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    public bool HasOpenAiApiKey => !string.IsNullOrWhiteSpace(_credentials.ReadOpenAiApiKey());

    public async Task<string> SendAsync(
        AiProviderSettings settings,
        IReadOnlyCollection<ChatMessage> conversation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (conversation.Count == 0)
        {
            throw new ArgumentException("Die Nachricht darf nicht leer sein.", nameof(conversation));
        }

        return settings.Provider switch
        {
            "OpenAI" => await SendOpenAiAsync(settings, conversation, cancellationToken),
            "Ollama" => await SendOllamaAsync(settings, conversation, cancellationToken),
            _ => throw new InvalidOperationException($"Der KI-Anbieter „{settings.Provider}“ wird nicht unterstützt.")
        };
    }

    public async Task<string> TestConnectionAsync(
        AiProviderSettings settings,
        CancellationToken cancellationToken = default)
    {
        if (settings.Provider == "Ollama")
        {
            var endpoint = ValidateOllamaEndpoint(settings.OllamaEndpoint);
            using var response = await _httpClient.GetAsync(
                new Uri(endpoint, "api/tags"),
                cancellationToken);
            response.EnsureSuccessStatusCode();
            using var document = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
            var models = document.RootElement.TryGetProperty("models", out var values)
                ? values.EnumerateArray()
                    .Select(model => model.TryGetProperty("name", out var name) ? name.GetString() : null)
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .ToArray()
                : [];

            if (models.Length == 0)
            {
                throw new InvalidOperationException("Ollama ist erreichbar, aber es ist noch kein Modell installiert. Installiere ein Modell, z. B. `ollama pull qwen3.5:2b`.");
            }

            return $"Ollama verbunden · {models.Length} Modell(e): {string.Join(", ", models.Take(4))}";
        }
        if (settings.Provider != "OpenAI")
        {
            throw new InvalidOperationException($"Der KI-Anbieter „{settings.Provider}“ wird nicht unterstützt.");
        }

        var apiKey = _credentials.ReadOpenAiApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("Hinterlege zuerst deinen API-Schlüssel unter Einstellungen → KI-Verbindung.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.openai.com/v1/models");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        using var openAiResponse = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(openAiResponse, cancellationToken);
        return "OpenAI verbunden · API-Schlüssel gültig.";
    }

    private async Task<string> SendOpenAiAsync(
        AiProviderSettings settings,
        IReadOnlyCollection<ChatMessage> conversation,
        CancellationToken cancellationToken)
    {
        var apiKey = _credentials.ReadOpenAiApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("Hinterlege zuerst deinen OpenAI-API-Schlüssel unter Einstellungen → KI-Verbindung.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "https://api.openai.com/v1/chat/completions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = JsonContent.Create(new
        {
            model = RequiredModel(settings.Model),
            messages = CreateMessages(conversation),
            max_completion_tokens = MaxCompletionTokens
        });

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken),
            cancellationToken: cancellationToken);
        if (!document.RootElement.TryGetProperty("choices", out var choices)
            || choices.GetArrayLength() == 0
            || !choices[0].TryGetProperty("message", out var message)
            || !message.TryGetProperty("content", out var content)
            || string.IsNullOrWhiteSpace(content.GetString()))
        {
            throw new InvalidDataException("OpenAI hat keine lesbare Chat-Antwort zurückgegeben.");
        }

        return content.GetString()!;
    }

    private async Task<string> SendOllamaAsync(
        AiProviderSettings settings,
        IReadOnlyCollection<ChatMessage> conversation,
        CancellationToken cancellationToken)
    {
        var endpoint = ValidateOllamaEndpoint(settings.OllamaEndpoint);
        using var response = await _httpClient.PostAsJsonAsync(
            new Uri(endpoint, "api/chat"),
            new
            {
                model = RequiredModel(settings.Model),
                messages = CreateMessages(conversation),
                stream = false,
                options = new { num_predict = MaxCompletionTokens }
            },
            cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken),
            cancellationToken: cancellationToken);
        if (!document.RootElement.TryGetProperty("message", out var message)
            || !message.TryGetProperty("content", out var content)
            || string.IsNullOrWhiteSpace(content.GetString()))
        {
            throw new InvalidDataException("Ollama hat keine lesbare Chat-Antwort zurückgegeben.");
        }

        return content.GetString()!;
    }

    private static object[] CreateMessages(IEnumerable<ChatMessage> conversation) =>
        [new { role = "system", content = "Du bist ULTRON, ein ruhiger, höflicher und technisch kompetenter Assistent. Antworte standardmäßig auf Deutsch. Behaupte nicht, Windows-Aktionen auszuführen, wenn kein entsprechendes Werkzeug verfügbar ist." },
         .. conversation.TakeLast(MaxContextMessages).Select(message => new
         {
             role = message.Role,
             content = message.Content.Length > MaxContextMessageCharacters
                 ? message.Content[..MaxContextMessageCharacters]
                 : message.Content
         })];

    private static string RequiredModel(string model) =>
        string.IsNullOrWhiteSpace(model)
            ? throw new InvalidOperationException("Gib in den KI-Einstellungen einen Modellnamen an.")
            : model.Trim();

    private static Uri ValidateOllamaEndpoint(string endpoint)
    {
        if (string.IsNullOrWhiteSpace(endpoint)
            || !Uri.TryCreate(endpoint.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException("Die Ollama-Adresse muss eine gültige HTTP- oder HTTPS-Adresse sein.");
        }

        if (uri.Scheme == Uri.UriSchemeHttp
            && !uri.IsLoopback)
        {
            throw new InvalidOperationException("Unverschlüsseltes HTTP ist nur für Ollama auf diesem Gerät erlaubt. Für einen entfernten Server muss HTTPS verwendet werden.");
        }

        var path = uri.AbsolutePath.TrimEnd('/');
        if (!string.IsNullOrEmpty(path) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
        {
            throw new InvalidOperationException("Die Ollama-Adresse enthält nur Server und optional Port, ohne Pfad, Parameter oder Fragment, z. B. http://localhost:11434.");
        }

        return new Uri(uri.GetLeftPart(UriPartial.Authority) + "/");
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var detail = await response.Content.ReadAsStringAsync(cancellationToken);
        if (detail.Length > 600)
        {
            detail = detail[..600];
        }

        throw new HttpRequestException(
            $"KI-Dienst meldet {(int)response.StatusCode} ({response.ReasonPhrase}): {detail}",
            null,
            response.StatusCode);
    }
}
