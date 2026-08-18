namespace KnowledgeHub.Application.Interfaces;

public interface ITextChunker
{
    List<string> Chunk(string text, int chunkSizeWords = 220, int overlapWords = 40);
}