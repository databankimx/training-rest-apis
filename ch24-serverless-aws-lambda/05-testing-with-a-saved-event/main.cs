using System.Text.Json;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using LoanCalculator;

// Every answer has the same shape as the calculation action: the request id, whether it worked, the errors, and the payment.
static APIGatewayProxyResponse Respond(int status, string? requestId, List<string> errors, decimal? payment = null)
{
    var answer = new Dictionary<string, object?> { ["RequestId"] = requestId, ["Success"] = status == 200, ["Errors"] = errors };
    if (payment is not null)
    {
        answer["MonthlyPayment"] = payment;
    }
    return new APIGatewayProxyResponse
    {
        StatusCode = status,
        Headers = new Dictionary<string, string> { ["Content-Type"] = "application/json" },
        Body = JsonSerializer.Serialize(answer),
    };
}

static APIGatewayProxyResponse Handler(APIGatewayProxyRequest request, ILambdaContext context)
{
    JsonElement body;
    try
    {
        body = JsonSerializer.Deserialize<JsonElement>(request.Body ?? "{}");
    }
    catch (JsonException)
    {
        return Respond(400, null, new List<string> { "The body must be JSON." });
    }
    if (body.ValueKind != JsonValueKind.Object)
    {
        return Respond(400, null, new List<string> { "The body must be a JSON object." });
    }

    string? requestId = body.TryGetProperty("RequestId", out var id) && id.ValueKind == JsonValueKind.String ? id.GetString() : null;
    var missing = new[] { "Amount", "AnnualRate", "TermMonths" }.Where(name => !body.TryGetProperty(name, out _)).ToList();
    if (missing.Count > 0)
    {
        return Respond(400, requestId, missing.Select(name => $"{name} is required.").ToList());
    }
    if (!body.GetProperty("Amount").TryGetDecimal(out var amount)
        || !body.GetProperty("AnnualRate").TryGetDecimal(out var annualRate)
        || !body.GetProperty("TermMonths").TryGetInt32(out var termMonths))
    {
        return Respond(400, requestId, new List<string> { "Amount and AnnualRate must be numbers, and TermMonths must be a whole number." });
    }

    List<string> errors = Validation.ValidateTerms(amount, annualRate, termMonths);
    if (errors.Count > 0)
    {
        return Respond(400, requestId, errors);
    }
    decimal payment = Payment.MonthlyPaymentFor(amount, annualRate, termMonths);
    return Respond(200, requestId, new List<string>(), payment);
}

// Checks: each line is one behavior of the handler. Each prints PASS or FAIL.
static APIGatewayProxyRequest Make(string body) => new APIGatewayProxyRequest { HttpMethod = "POST", Path = "/calculate-payment", Body = body };

bool Check(string name, bool passed)
{
    Console.WriteLine($"{(passed ? "PASS" : "FAIL")} {name}");
    return passed;
}

string saved = "{\"RequestId\":\"lesson-1\",\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}";
APIGatewayProxyResponse ok = Handler(Make(saved), null!);
var results = new List<bool>
{
    Check("saved terms answer 200", ok.StatusCode == 200),
    Check("the payment is 860.66", ok.Body.Contains("\"MonthlyPayment\":860.66")),
    Check("a loan rule answers 400", Handler(Make("{\"Amount\":-5,\"AnnualRate\":0.06,\"TermMonths\":12}"), null!).StatusCode == 400),
    Check("a missing term answers 400", Handler(Make("{\"Amount\":10000,\"AnnualRate\":0.06}"), null!).StatusCode == 400),
    Check("text that is not JSON answers 400", Handler(Make("not json"), null!).StatusCode == 400),
};
Console.WriteLine($"{results.Count(r => r)} of {results.Count} checks passed");
return results.All(r => r) ? 0 : 1;
