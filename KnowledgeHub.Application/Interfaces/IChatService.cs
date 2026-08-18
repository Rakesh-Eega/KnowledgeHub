namespace KnowledgeHub.Application.Interfaces;

public interface IChatService
{
    Task<string> GenerateAsync(string systemPrompt, string userPrompt, CancellationToken ct = default);
}