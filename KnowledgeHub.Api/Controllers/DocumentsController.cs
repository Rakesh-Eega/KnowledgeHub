using KnowledgeHub.Application.DTOs;
using KnowledgeHub.Application.Services;
using Microsoft.AspNetCore.Mvc;
using PDFtoImage;
using SkiaSharp;
using System.Text;
using Tesseract;
using UglyToad.PdfPig;

namespace KnowledgeHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DocumentsController : ControllerBase
{
    private readonly DocumentIngestionService _ingestionService;
    private readonly ILogger<DocumentsController> _logger;

    public DocumentsController(DocumentIngestionService ingestionService, ILogger<DocumentsController> logger)
    {
        _ingestionService = ingestionService;
        _logger = logger;
    }

    [HttpPost("upload")]
    [RequestSizeLimit(50_000_000)]
    public async Task<ActionResult<IngestResult>> Upload(IFormFile file, CancellationToken ct)
    {
        if (file.Length == 0) return BadRequest("Empty file.");

        string text;
        await using var stream = file.OpenReadStream();

        if (Path.GetExtension(file.FileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            text = ExtractPdfText(stream);
        }
        else
        {
            using var reader = new StreamReader(stream);
            text = await reader.ReadToEndAsync(ct);
        }

        if (string.IsNullOrWhiteSpace(text)) return BadRequest("Could not extract any text from the file.");

        var result = await _ingestionService.IngestAsync(file.FileName, file.ContentType, text, ct);
        _logger.LogInformation("Ingested {FileName} into {ChunkCount} chunks", result.FileName, result.ChunkCount);

        return Ok(result);
    }

    private static string ExtractPdfText(Stream pdfStream)
    {
        using var buffer = new MemoryStream();
        pdfStream.CopyTo(buffer);
        var pdfBytes = buffer.ToArray();

        var sb = new StringBuilder();
        TesseractEngine? ocrEngine = null;

        try
        {
            using var document = PdfDocument.Open(pdfBytes);
            var pageIndex = 0;

            foreach (var page in document.GetPages())
            {
                var pageText = page.Text;

                if (string.IsNullOrWhiteSpace(pageText) || pageText.Trim().Length < 20)
                {
                    ocrEngine ??= new TesseractEngine(
                        Path.Combine(AppContext.BaseDirectory, "tessdata"), "eng", EngineMode.Default);

                    // Fresh, independent stream each time - PDFtoImage/PDFium may
                    // close whatever stream it's given, so never share PdfPig's.
                    using var renderStream = new MemoryStream(pdfBytes);
                    using var bitmap = Conversion.ToImage(
                        renderStream, page: pageIndex, options: new RenderOptions(Dpi: 200));

                    using var pngStream = new MemoryStream();
                    bitmap.Encode(pngStream, SKEncodedImageFormat.Png, 100);

                    using var img = Pix.LoadFromMemory(pngStream.ToArray());
                    using var ocrResult = ocrEngine.Process(img);
                    pageText = ocrResult.GetText();
                }

                sb.AppendLine(pageText);
                sb.AppendLine();
                pageIndex++;
            }
        }
        finally
        {
            ocrEngine?.Dispose();
        }

        return sb.ToString();
    }
}