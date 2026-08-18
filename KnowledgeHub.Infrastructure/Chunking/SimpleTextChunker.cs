using KnowledgeHub.Application.Interfaces;

namespace KnowledgeHub.Infrastructure.Chunking;

public class SimpleTextChunker : ITextChunker
{
    public List<string> Chunk(string text, int chunkSizeWords = 220, int overlapWords = 40)
    {
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var chunks = new List<string>();
        if (words.Length == 0) return chunks;

        var step = Math.Max(1, chunkSizeWords - overlapWords);

        for (var start = 0; start < words.Length; start += step)
        {
            var length = Math.Min(chunkSizeWords, words.Length - start);
            chunks.Add(string.Join(' ', words.Skip(start).Take(length)));
            if (start + length >= words.Length) break;
        }

        return chunks;
    }
}