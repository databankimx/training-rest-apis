using System.Globalization;
using System.Text.Json;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// A controller groups the endpoints for one part of the API. Each public method answers one request.
public sealed class CoreController : ControllerBase
{
    // GET / answers with a short hint, so a browser has something to show.
    [HttpGet("")]
    public ContentResult Index() =>
        Content("Loan Calculator reference server. Try GET /ping.", "text/plain");

    // GET /ping answers with the current time and the words "online".
    [HttpGet("ping")]
    public ContentResult Ping()
    {
        string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        return Content($"{stamp} - Loan Calculator is online", "text/plain");
    }

    // POST /test reads the body and echoes the RequestId back. This version trusts the body completely.
    [HttpPost("test")]
    public async Task<IActionResult> Test()
    {
        using var reader = new StreamReader(Request.Body);
        string text = await reader.ReadToEndAsync();
        using var document = JsonDocument.Parse(text);
        string? requestId = document.RootElement.GetProperty("RequestId").GetString();
        return Ok(new ResponseBase { RequestId = requestId, Success = true });
    }
}
