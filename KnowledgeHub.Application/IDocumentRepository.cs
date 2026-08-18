using KnowledgeHub.Domain.Entities;

namespace KnowledgeHub.Application.Interfaces;

public interface IDocumentRepository
{
    Task AddDocumentAsync(Document document, CancellationToken ct = default);

    Task<List<(DocumentChunk Chunk, double Distance)>> SearchSimilarChunksAsync(
        float[] queryEmbedding, int topK = 5, CancellationToken ct = default);

    Task SaveChangesAsync(CancellationToken ct = default);
}