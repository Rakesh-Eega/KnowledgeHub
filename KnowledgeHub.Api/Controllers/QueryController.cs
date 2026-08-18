using Microsoft.AspNetCore.Mvc;
using KnowledgeHub.Application.DTOs;
using KnowledgeHub.Application.Services;

namespace KnowledgeHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class QueryController : ControllerBase
{
    private readonly RagQueryService _queryService;

    public QueryController(RagQueryService queryService) => _queryService = queryService;

    [HttpPost]
    public async Task<ActionResult<RagQueryResponse>> Ask(RagQueryRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Question)) return BadRequest("Question cannot be empty.");
        var response = await _queryService.AskAsync(request, ct);
        return Ok(response);
    }
}