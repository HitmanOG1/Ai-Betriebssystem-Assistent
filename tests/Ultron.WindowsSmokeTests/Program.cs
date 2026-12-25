using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Ultron.Desktop.Models;
using Ultron.Desktop.Services;

if (!OperatingSystem.IsWindows())
{
    Console.WriteLine("Windows-only smoke tests skipped on this platform.");
    return;
}

var temporaryDirectory = Path.Combine(Path.GetTempPath(), $"ultron-windows-smoke-{Guid.NewGuid():N}");
Directory.CreateDirectory(temporaryDirectory);

try
{
    VerifyAiSettingsPersistence(temporaryDirectory);
    VerifyWindowsCredentialRoundTrip();
    await VerifyOllamaChatAndEndpointSafety();
    Console.WriteLine("ULTRON Windows smoke tests passed.");
}
finally
{
    if (Directory.Exists(temporaryDirectory))
    {
        Directory.Delete(temporaryDirectory, recursive: true);
    }
}

static void VerifyAiSettingsPersistence(string temporaryDirectory)
{
    var path = Path.Combine(temporaryDirectory, "ai-settings.json");
    var store = new AiSettingsStore(path);
    var configured = new AiProviderSettings("Ollama", "test-model", "http://localhost:11434");

    store.Save(configured);

    if (store.Load() != configured)
    {
        throw new InvalidOperationException("KI-Anbietereinstellungen wurden nicht korrekt gespeichert.");
    }
}

static void VerifyWindowsCredentialRoundTrip()
{
    var target = $"ULTRON AI/SmokeTest/{Guid.NewGuid():N}";
    var store = new WindowsCredentialStore(target);
    var testKey = $"ultron-test-{Guid.NewGuid():N}";

    try
    {
        store.SaveOpenAiApiKey(testKey);
        if (!string.Equals(store.ReadOpenAiApiKey(), testKey, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Der Windows-Anmeldeinformationsspeicher hat den Testschlüssel nicht korrekt zurückgegeben.");
        }
    }
    finally
    {
        store.DeleteOpenAiApiKey();
    }

    if (store.ReadOpenAiApiKey() is not null)
    {
        throw new InvalidOperationException("Der Windows-Anmeldeinformationsspeicher hat den gelöschten Testschlüssel behalten.");
    }
}

static async Task VerifyOllamaChatAndEndpointSafety()
{
    var handler = new OllamaHandler();
    using var client = new HttpClient(handler);
    var service = new AiChatService(new WindowsCredentialStore("ULTRON AI/UnusedSmokeTest"), client);
    var settings = new AiProviderSettings("Ollama", "test-model", "http://localhost:11434");
    var models = await service.TestConnectionAsync(settings);
    if (!models.Contains("test-model", StringComparison.Ordinal))
    {
        throw new InvalidOperationException("Der Ollama-Verbindungstest hat die verfügbaren Modelle nicht angezeigt.");
    }

    var response = await service.SendAsync(
        settings,
        Enumerable.Range(0, 15)
            .Select(_ => new ChatMessage("user", new string('x', 4000), DateTime.UtcNow))
            .ToArray());
    if (response != "Testantwort")
    {
        throw new InvalidOperationException("Die Ollama-Chatantwort wurde nicht korrekt gelesen.");
    }

    var requestCount = handler.RequestCount;
    try
    {
        await service.TestConnectionAsync(settings with { OllamaEndpoint = "http://example.com" });
        throw new InvalidOperationException("Unverschlüsseltes HTTP zu einem entfernten Ollama-Server hätte abgelehnt werden müssen.");
    }
    catch (InvalidOperationException exception) when (exception.Message.Contains("Unverschlüsseltes HTTP", StringComparison.Ordinal))
    {
    }

    if (handler.RequestCount != requestCount)
    {
        throw new InvalidOperationException("Eine unsichere Ollama-Adresse hat trotzdem eine Netzwerkanfrage ausgelöst.");
    }
}

sealed class OllamaHandler : HttpMessageHandler
{
    public int RequestCount { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        RequestCount++;
        if (request.RequestUri?.AbsolutePath == "/api/tags")
        {
            return JsonResponse("""{"models":[{"name":"test-model"}]}""");
        }
        if (request.RequestUri?.AbsolutePath == "/api/chat")
        {
            var payload = await request.Content!.ReadAsStringAsync(cancellationToken);
            using var document = JsonDocument.Parse(payload);
            if (document.RootElement.GetProperty("model").GetString() != "test-model")
            {
                throw new InvalidOperationException("Der Chat hat nicht das konfigurierte Ollama-Modell verwendet.");
            }
            if (document.RootElement.GetProperty("messages").GetArrayLength() != 13
                || document.RootElement.GetProperty("messages")[1].GetProperty("content").GetString()?.Length != 3000
                || document.RootElement.GetProperty("options").GetProperty("num_predict").GetInt32() != 1024)
            {
                throw new InvalidOperationException("Der Ollama-Aufruf hat die konfigurierten Kontext- oder Antwortlimits nicht eingehalten.");
            }

            return JsonResponse("""{"message":{"role":"assistant","content":"Testantwort"}}""");
        }

        throw new InvalidOperationException($"Unerwarteter Ollama-Endpunkt: {request.RequestUri}");
    }

    private static HttpResponseMessage JsonResponse(string json) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
}
