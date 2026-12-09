using LoanCalculator;
using Microsoft.AspNetCore.Mvc;

namespace LoanCalculator.ReferenceServer.Controllers;

// The action design (Chapter 2): it works out the payment and stores nothing.
public sealed class CalculatePaymentController : ApiControllerBase
{
    [HttpPost("calculate-payment")]
    public async Task<IActionResult> Calculate()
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
        var request = new LoanRequest
        {
            RequestId = requestId!,
            Amount = terms.Amount,
            AnnualRate = terms.AnnualRate,
            TermMonths = terms.TermMonths,
        };
        return Ok(Calculation.CalculatePayment(request));
    }
}
