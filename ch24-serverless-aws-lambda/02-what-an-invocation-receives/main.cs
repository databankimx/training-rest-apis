using System.Text.Json;
using Amazon.Lambda.APIGatewayEvents;

// The saved API Gateway event for one request. The same content is in samples/events/calculate-payment.json.
string eventJson = """
{
  "resource": "/calculate-payment",
  "path": "/calculate-payment",
  "httpMethod": "POST",
  "headers": { "Accept": "application/json", "Content-Type": "application/json" },
  "queryStringParameters": null,
  "pathParameters": null,
  "requestContext": { "httpMethod": "POST", "stage": "prod", "requestId": "c6af9ac6-7b61-11e6-9a41-93e8deadbeef" },
  "body": "{\"RequestId\":\"lesson-1\",\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}",
  "isBase64Encoded": false
}
""";

var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
APIGatewayProxyRequest request = JsonSerializer.Deserialize<APIGatewayProxyRequest>(eventJson, options)!;

Console.WriteLine($"Method: {request.HttpMethod}");
Console.WriteLine($"Path: {request.Path}");
Console.WriteLine($"Content type: {request.Headers["Content-Type"]}");
Console.WriteLine($"The body is a {request.Body.GetType().Name}");

using JsonDocument body = JsonDocument.Parse(request.Body);
Console.WriteLine("Body fields: " + string.Join(", ", body.RootElement.EnumerateObject().Select(p => p.Name)));
