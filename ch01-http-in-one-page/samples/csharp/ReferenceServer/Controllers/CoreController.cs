using System.Globalization;
using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.Ch01.ReferenceServer.Controllers;

// The two core endpoints every API has (Chapter 0 specifies them, and Chapter 1 builds them): Ping and Test.
public sealed class CoreController : ApiControllerBase
{
    [HttpGet("")]
    public ContentResult Index() =>
        Content("Loan Calculator reference server. Try GET /ping.", "text/plain");

    [HttpGet("ping")]
    public ContentResult Ping()
    {
        string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        return Content($"{stamp} - Loan Calculator is online", "text/plain");
    }

    [HttpPost("test")]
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
        return Ok(new ResponseBase { RequestId = requestId, Success = true });
    }
}
