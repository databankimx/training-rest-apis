using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using LoanCalculator;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

// Five checks. Each one sends a body built in code to the answer logic and compares the result.
bool Check(string name, bool ok)
{
    Console.WriteLine((ok ? "PASS " : "FAIL ") + name);
    return ok;
}

var results = new List<bool>();

var (goodStatus, goodBody) = CalculatePayment.Answer("""{"RequestId":"lesson-1","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""");
using var good = JsonDocument.Parse(goodBody);
results.Add(Check("valid request returns 200", goodStatus == 200));
results.Add(Check("valid request has the monthly payment", good.RootElement.GetProperty("MonthlyPayment").GetDecimal() == 860.66m));
results.Add(Check("RequestId is echoed", good.RootElement.GetProperty("RequestId").GetString() == "lesson-1"));

var (badStatus, _) = CalculatePayment.Answer("""{"RequestId":"lesson-2","Amount":-5,"AnnualRate":0.06,"TermMonths":12}""");
results.Add(Check("negative amount returns 422", badStatus == 422));

var (notJsonStatus, _) = CalculatePayment.Answer("not json");
results.Add(Check("non-JSON body returns 400", notJsonStatus == 400));

Console.WriteLine($"{results.Count(r => r)} of {results.Count} checks passed");

// The answer logic. It reads the body text, checks the terms, calculates the payment, and returns a status code and a JSON body.
public static class CalculatePayment
{
    public static (int Status, string Body) Answer(string requestText)
    {
        JsonElement body;
        try
        {
            body = JsonDocument.Parse(requestText).RootElement;
        }
        catch (JsonException)
        {
            return Respond(400, null, new List<string> { "The body must be JSON." }, null);
        }

        if (body.ValueKind != JsonValueKind.Object)
        {
            return Respond(400, null, new List<string> { "The body must be a JSON object." }, null);
        }

        string? requestId = body.TryGetProperty("RequestId", out var idElement) && idElement.ValueKind == JsonValueKind.String
            ? idElement.GetString()
            : null;

        var missing = new List<string>();
        foreach (var name in new[] { "Amount", "AnnualRate", "TermMonths" })
        {
            if (!body.TryGetProperty(name, out _))
            {
                missing.Add($"{name} is required.");
            }
        }
        if (missing.Count > 0)
        {
            return Respond(400, requestId, missing, null);
        }

        decimal amount;
        decimal annualRate;
        int termMonths;
        try
        {
            amount = body.GetProperty("Amount").GetDecimal();
            annualRate = body.GetProperty("AnnualRate").GetDecimal();
            termMonths = body.GetProperty("TermMonths").GetInt32();
        }
        catch (Exception ex) when (ex is FormatException or InvalidOperationException)
        {
            return Respond(400, requestId, new List<string> { "Amount, AnnualRate and TermMonths must be numbers." }, null);
        }

        var errors = Validation.ValidateTerms(amount, annualRate, termMonths);
        if (errors.Count > 0)
        {
            return Respond(422, requestId, errors, null);
        }

        decimal payment = Payment.MonthlyPaymentFor(amount, annualRate, termMonths);
        return Respond(200, requestId, new List<string>(), payment);
    }

    // Every answer goes through one method, so each one has the same keys.
    private static (int Status, string Body) Respond(int status, string? requestId, List<string> errors, decimal? payment)
    {
        var answer = new Dictionary<string, object?>
        {
            ["RequestId"] = requestId,
            ["Success"] = status == 200,
            ["Errors"] = errors,
        };
        if (payment is not null)
        {
            answer["MonthlyPayment"] = payment;
        }
        return (status, JsonSerializer.Serialize(answer));
    }
}

// The HTTP trigger: the route, the method and who may call it. The function hands the request body to the answer logic.
public class CalculatePaymentFunction
{
    [Function("calculate-payment")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "calculate-payment")] HttpRequestData req)
    {
        string requestText = await req.ReadAsStringAsync() ?? string.Empty;
        var (status, body) = CalculatePayment.Answer(requestText);

        var response = req.CreateResponse((HttpStatusCode)status);
        response.Headers.Add("Content-Type", "application/json");
        await response.WriteStringAsync(body);
        return response;
    }
}
