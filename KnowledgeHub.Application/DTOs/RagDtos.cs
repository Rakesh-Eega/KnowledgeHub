namespace KnowledgeHub.Application.DTOs;

public record IngestResult(Guid DocumentId, string FileName, int ChunkCount);
public record RagQueryRequest(string Question, int TopK = 5);
public record RetrievedChunk(Guid ChunkId, Guid DocumentId, string SourceFileName, int ChunkIndex, string Content, double SimilarityScore);
public record RagQueryResponse(string Answer, List<RetrievedChunk> Sources);