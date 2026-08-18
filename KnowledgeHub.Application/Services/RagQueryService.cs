using System.Text;
using KnowledgeHub.Application.DTOs;
using KnowledgeHub.Application.Interfaces;

namespace KnowledgeHub.Application.Services;

public class RagQueryService
{
    private const string SystemPrompt =
        "You are a helpful assistant answering questions using only the provided context. " +
        "If the context does not contain the answer, say you don't know instead of guessing. " +
        "Cite which source each fact comes from using the [n] markers given in the context.";

    private readonly IEmbeddingService _embeddingService;
    private readonly IDocumentRepository _repository;
    private readonly IChatService _chatService;

    public RagQueryService(IEmbeddingService embeddingService, IDocumentRepository repository, IChatService chatService)
    {
        _embeddingService = embeddingService;
        _repository = repository;
        _chatService = chatService;
    }

    public async Task<RagQueryResponse> AskAsync(RagQueryRequest request, CancellationToken ct = default)
    {
        var queryEmbedding = await _embeddingService.EmbedAsync(request.Question, ct);
        var results = await _repository.SearchSimilarChunksAsync(queryEmbedding, request.TopK, ct);

        if (results.Count == 0)
            return new RagQueryResponse("I don't have any ingested documents to answer that from yet.", new List<RetrievedChunk>());

        var sources = results
            .Select((r, i) => new RetrievedChunk(
                r.Chunk.Id, r.Chunk.DocumentId, r.Chunk.Document?.FileName ?? "unknown",
                r.Chunk.ChunkIndex, r.Chunk.Content,
                SimilarityScore: Math.Round(1 - (r.Distance / 2), 4)))
            .ToList();

        var contextBlock = BuildContextBlock(sources);
        var userPrompt = $"Context:\n{contextBlock}\n\nQuestion: {request.Question}";
        var answer = await _chatService.GenerateAsync(SystemPrompt, userPrompt, ct);

        return new RagQueryResponse(answer, sources);
    }

    private static string BuildContextBlock(List<RetrievedChunk> sources)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < sources.Count; i++)
        {
            sb.AppendLine($"[{i + 1}] (source: {sources[i].SourceFileName})");
            sb.AppendLine(sources[i].Content);
            sb.AppendLine();
        }
        return sb.ToString();
    }
}