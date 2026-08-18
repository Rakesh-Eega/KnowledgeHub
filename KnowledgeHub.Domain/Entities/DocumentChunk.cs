using Pgvector;

namespace KnowledgeHub.Domain.Entities;

public class DocumentChunk
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DocumentId { get; set; }
    public Document? Document { get; set; }
    public int ChunkIndex { get; set; }
    public string Content { get; set; } = string.Empty;

    // Pgvector.Vector is a thin wrapper over a float array, not EF-specific,
    // so it's fine to reference directly from the domain layer.
    public Vector? Embedding { get; set; }
}