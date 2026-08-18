namespace KnowledgeHub.Domain.Entities;

public class Document
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
    public string RawText { get; set; } = string.Empty;
    public List<DocumentChunk> Chunks { get; set; } = new();
}