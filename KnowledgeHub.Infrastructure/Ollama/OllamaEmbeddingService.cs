using System.Net.Http.Json;
using System.Text.Json.Serialization;
using KnowledgeHub.Application.Interfaces;

namespace KnowledgeHub.Infrastructure.Ollama;

public class OllamaOptions
{
    public string BaseUrl { get; set; } = "http://localhost:11434";
    public string EmbeddingModel { get; set; } = "nomic-embed-text";
    public string ChatModel { get; set; } = "llama3.1";
}

public class OllamaEmbeddingService : IEmbeddingService
{
    private readonly HttpClient _http;
    private readonly OllamaOptions _options;

    public OllamaEmbeddingService(HttpClient http, OllamaOptions options)
    {
        _http = http;
        _options = options;
    }

    public async Task<float[]> EmbedAsync(string text, CancellationToken ct = default)
    {
        var result = await EmbedBatchAsync(new[] { text }, ct);
        return result[0];
    }

    public async Task<IReadOnlyList<float[]>> EmbedBatchAsync(IEnumerable<string> texts, CancellationToken ct = default)
    {
        var request = new EmbedRequest(_options.EmbeddingModel, texts.ToArray());
        var response = await _http.PostAsJsonAsync($"{_options.BaseUrl}/api/embed", request, ct);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<EmbedResponse>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Ollama returned an empty embedding response.");

        return body.Embeddings;
    }

    private record EmbedRequest([property: JsonPropertyName("model")] string Model, [property: JsonPropertyName("input")] string[] Input);
    private record EmbedResponse([property: JsonPropertyName("embeddings")] float[][] Embeddings);
}