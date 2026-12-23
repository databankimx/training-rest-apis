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

    // POST /test checks the header, then the body, then RequestId before it uses them.
    [HttpPost("test")]
    public async Task<IActionResult> Test()
    {
        if (!Requests.IsJson(Request))
        {
            return StatusCode(415, new ResponseBase { Success = false, Errors = new List<string> { "The Content-Type must be application/json." } });
        }
        var errors = new List<string>();
        var body = await Requests.ReadBodyAsync(Request, errors);
        if (body is null)
        {
            return BadRequest(new ResponseBase { Success = false, Errors = errors });
        }
        string? requestId = Requests.ReadRequestId(body.Value, errors);
        if (requestId is null)
        {
            return BadRequest(new ResponseBase { Success = false, Errors = errors });
        }
        return Ok(new ResponseBase { RequestId = requestId, Success = true });
    }
}
