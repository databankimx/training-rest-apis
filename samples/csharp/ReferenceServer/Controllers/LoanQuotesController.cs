using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.ReferenceServer.Controllers;

// The resource design (Chapter 2): quotes are created, read, updated, listed, and deleted.
public sealed class LoanQuotesController : ApiControllerBase
{
    private readonly QuoteStore _store;

    public LoanQuotesController(QuoteStore store)
    {
        _store = store;
    }

    [HttpPost("loan-quotes")]
    public async Task<IActionResult> Create()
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
        LoanTerms? terms = Requests.ReadTerms(body.Value, errors);
        if (errors.Count > 0 || terms is null)
        {
            return Rejected(400, requestId, errors);
        }
        var quote = _store.Create(terms.Amount, terms.AnnualRate, terms.TermMonths);
        Response.Headers.Location = $"/loan-quotes/{quote.Id}";
        return StatusCode(201, QuoteMapping.ToResponse(quote, requestId));
    }

    [HttpGet("loan-quotes")]
    public IActionResult ListQuotes()
    {
        var quotes = _store.ListAll().Select(quote => QuoteMapping.ToResponse(quote, null)).ToList();
        return Ok(new QuoteListResponse { Quotes = quotes });
    }

    [HttpGet("loan-quotes/{id}")]
    public IActionResult Get(string id)
    {
        var quote = _store.Get(id);
        if (quote is null)
        {
            return NotFoundQuote(id);
        }
        return Ok(QuoteMapping.ToResponse(quote, null));
    }

    [HttpGet("loan-quotes/{id}/schedule")]
    public IActionResult Schedule(string id)
    {
        var rows = _store.Schedule(id);
        if (rows is null)
        {
            return NotFoundQuote(id);
        }
        return Ok(new ScheduleResponse { Payments = rows.ToList() });
    }

    [HttpPut("loan-quotes/{id}")]
    public async Task<IActionResult> Update(string id)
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
        LoanTerms? terms = Requests.ReadTerms(body.Value, errors);
        if (errors.Count > 0 || terms is null)
        {
            return Rejected(400, requestId, errors);
        }
        var quote = _store.Update(id, terms.Amount, terms.AnnualRate, terms.TermMonths);
        if (quote is null)
        {
            return NotFoundQuote(id);
        }
        return Ok(QuoteMapping.ToResponse(quote, requestId));
    }

    [HttpDelete("loan-quotes/{id}")]
    public IActionResult Delete(string id)
    {
        if (!_store.Delete(id))
        {
            return NotFoundQuote(id);
        }
        return NoContent();
    }

    private IActionResult NotFoundQuote(string id) =>
        Rejected(404, null, new List<string> { $"No quote has the Id {id}." });
}
