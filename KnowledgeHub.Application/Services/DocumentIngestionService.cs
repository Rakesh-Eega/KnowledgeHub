using KnowledgeHub.Application.DTOs;
using KnowledgeHub.Application.Interfaces;
using KnowledgeHub.Domain.Entities;

namespace KnowledgeHub.Application.Services;

public class DocumentIngestionService
{
    private readonly ITextChunker _chunker;
    private readonly IEmbeddingService _embeddingService;
    private readonly IDocumentRepository _repository;

    public DocumentIngestionService(ITextChunker chunker, IEmbeddingService embeddingService, IDocumentRepository repository)
    {
        _chunker = chunker;
        _embeddingService = embeddingService;
        _repository = repository;
    }

    public async Task<IngestResult> IngestAsync(string fileName, string contentType, string extractedText, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(extractedText))
            throw new ArgumentException("No text content to ingest.", nameof(extractedText));

        var chunkTexts = _chunker.Chunk(extractedText);
        var embeddings = await _embeddingService.EmbedBatchAsync(chunkTexts, ct);

        var document = new Document { FileName = fileName, ContentType = contentType, RawText = extractedText };

        for (var i = 0; i < chunkTexts.Count; i++)
        {
            document.Chunks.Add(new DocumentChunk
            {
                DocumentId = document.Id,
                ChunkIndex = i,
                Content = chunkTexts[i],
                Embedding = new Pgvector.Vector(embeddings[i]),
            });
        }

        await _repository.AddDocumentAsync(document, ct);
        await _repository.SaveChangesAsync(ct);

        return new IngestResult(document.Id, document.FileName, document.Chunks.Count);
    }
}