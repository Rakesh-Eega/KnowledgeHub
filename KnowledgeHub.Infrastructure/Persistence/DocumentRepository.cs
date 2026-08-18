using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using KnowledgeHub.Application.Interfaces;
using KnowledgeHub.Domain.Entities;

namespace KnowledgeHub.Infrastructure.Persistence;

public class DocumentRepository : IDocumentRepository
{
    private readonly AppDbContext _db;

    public DocumentRepository(AppDbContext db) => _db = db;

    public async Task AddDocumentAsync(Document document, CancellationToken ct = default)
        => await _db.Documents.AddAsync(document, ct);

    public async Task<List<(DocumentChunk Chunk, double Distance)>> SearchSimilarChunksAsync(
        float[] queryEmbedding, int topK = 5, CancellationToken ct = default)
    {
        var vector = new Vector(queryEmbedding);

        var results = await _db.DocumentChunks
            .AsNoTracking()
            .Include(c => c.Document)
            .OrderBy(c => c.Embedding!.CosineDistance(vector))
            .Select(c => new { Chunk = c, Distance = c.Embedding!.CosineDistance(vector) })
            .Take(topK)
            .ToListAsync(ct);

        return results.Select(r => (r.Chunk, (double)r.Distance)).ToList();
    }

    public async Task SaveChangesAsync(CancellationToken ct = default)
        => await _db.SaveChangesAsync(ct);
}