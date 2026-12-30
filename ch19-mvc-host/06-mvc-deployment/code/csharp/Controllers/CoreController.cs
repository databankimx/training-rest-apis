using System.Globalization;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch15.Mvc.Controllers;

// Ping, and the two Test routes. Both Test routes give the same answer.
public sealed class CoreController : ApiControllerBase
{
    [HttpGet("")]
    [ProducesResponseType(200)]
    public ContentResult Index() =>
        Content("Loan Calculator reference server. Try GET /ping.", "text/plain");

    [HttpGet("ping")]
    [ProducesResponseType(200)]
    public ContentResult Ping()
    {
        string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        return Content($"{stamp} - Loan Calculator is online", "text/plain");
    }

    [HttpPost("test")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(415)]
    public async Task<IActionResult> Test()
    {
        if (!Requests.IsJson(Request))
        {
            return RejectUnsupportedType();
        }
        var errors = new List<string>();
        var body = await Requests.ReadBodyAsync(Request, errors);
        if (body is null)
        {
            return Rejected(400, null, errors);
        }
        string? requestId = Requests.ReadRequestId(body.Value, errors);
        if (errors.Count > 0)
        {
            return Rejected(400, requestId, errors);
        }
        return Answer(requestId);
    }

    [HttpGet("test/{requestId}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public IActionResult TestByUrl(string requestId) => Answer(requestId);

    // The one answer both Test routes give: the same RequestId, back as a successful response.
    private IActionResult Answer(string? requestId)
    {
        if (string.IsNullOrWhiteSpace(requestId))
        {
            return Rejected(400, null, new List<string> { "RequestId is required." });
        }
        return Ok(new ResponseBase { RequestId = requestId, Success = true });
    }
}
