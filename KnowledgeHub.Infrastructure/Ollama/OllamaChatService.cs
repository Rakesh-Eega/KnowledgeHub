using System.Net.Http.Json;
using System.Text.Json.Serialization;
using KnowledgeHub.Application.Interfaces;

namespace KnowledgeHub.Infrastructure.Ollama;

public class OllamaChatService : IChatService
{
    private readonly HttpClient _http;
    private readonly OllamaOptions _options;

    public OllamaChatService(HttpClient http, OllamaOptions options)
    {
        _http = http;
        _options = options;
    }

    public async Task<string> GenerateAsync(string systemPrompt, string userPrompt, CancellationToken ct = default)
    {
        var request = new ChatRequest(_options.ChatModel,
            new[] { new ChatMessage("system", systemPrompt), new ChatMessage("user", userPrompt) },
            Stream: false);

        var response = await _http.PostAsJsonAsync($"{_options.BaseUrl}/api/chat", request, ct);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<ChatResponse>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Ollama returned an empty chat response.");

        return body.Message.Content;
    }

    private record ChatRequest([property: JsonPropertyName("model")] string Model, [property: JsonPropertyName("messages")] ChatMessage[] Messages, [property: JsonPropertyName("stream")] bool Stream);
    private record ChatMessage([property: JsonPropertyName("role")] string Role, [property: JsonPropertyName("content")] string Content);
    private record ChatResponse([property: JsonPropertyName("message")] ChatMessage Message);
}