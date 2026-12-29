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

// Run the handler with the saved event, the same request the calculation action received.
var request = new APIGatewayProxyRequest
{
    HttpMethod = "POST",
    Path = "/calculate-payment",
    Body = "{\"RequestId\":\"lesson-1\",\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}",
};
APIGatewayProxyResponse response = Handler(request, null!);
Console.WriteLine(response.StatusCode);
Console.WriteLine(response.Body);
