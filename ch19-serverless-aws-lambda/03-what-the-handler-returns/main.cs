using System.Text.Json;
using Amazon.Lambda.APIGatewayEvents;

// A handler returns a response object. API Gateway reads three properties: StatusCode, Headers and Body.
static APIGatewayProxyResponse Handler()
{
    var answer = new { RequestId = "lesson-1", Success = true, Errors = new List<string>(), MonthlyPayment = 860.66m };
    return new APIGatewayProxyResponse
    {
        StatusCode = 200,
        Headers = new Dictionary<string, string> { ["Content-Type"] = "application/json" },
        Body = JsonSerializer.Serialize(answer),
    };
}

APIGatewayProxyResponse response = Handler();
Console.WriteLine($"StatusCode: {response.StatusCode}");
Console.WriteLine($"Headers: {response.Headers["Content-Type"]}");
Console.WriteLine($"Body: {response.Body}");
Console.WriteLine($"The body is a {response.Body.GetType().Name}");
