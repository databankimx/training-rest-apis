using System.Globalization;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// Ping and Test, the two core endpoints.
public sealed class CoreController : ApiControllerBase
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
            return Rejected(415, null, new List<string> { "The Content-Type must be application/json." });
        }
        var errors = new List<string>();
        var body = await Requests.ReadBodyAsync(Request, errors);
        if (body is null)
        {
            return Rejected(400, null, errors);
        }
        string? requestId = Requests.ReadRequestId(body.Value, errors);
        if (requestId is null)
        {
            return Rejected(400, null, errors);
        }
        return Ok(new ResponseBase { RequestId = requestId, Success = true });
    }

    // GET /test/{requestId} takes RequestId from the address, and runs the same check.
    [HttpGet("test/{requestId}")]
    public IActionResult TestByUrl(string requestId)
    {
        if (!Requests.IsValidRequestId(requestId))
        {
            return Rejected(400, null, new List<string> { "RequestId is required." });
        }
        return Ok(new ResponseBase { RequestId = requestId, Success = true });
    }
}
