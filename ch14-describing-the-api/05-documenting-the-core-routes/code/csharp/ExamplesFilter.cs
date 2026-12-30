using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace LoanCalculator.Ch01.ReferenceServer;

// Adds the example answers and request body examples that the description shows. Each example matches what the server really sends.
public sealed class ExamplesFilter : IOperationFilter
{
    private const string QuoteExample = """{"Success":true,"Errors":[],"Id":"7c9e6679-7425-40de-944b-e07fc1f90ae7","Amount":10000,"AnnualRate":0.06,"TermMonths":12,"MonthlyPayment":860.66,"TotalPaid":10327.92,"Status":"Open"}""";
    private const string CreateExample = """{"RequestId":"lesson-1","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""";
    private const string TestExample = """{"RequestId":"lesson-1","Success":true,"Errors":[]}""";
    private const string TestBody = """{"RequestId":"lesson-1"}""";
    private const string PaymentExample = """{"Success":true,"Errors":[],"MonthlyPayment":860.66}""";
    private const string PaymentBody = """{"RequestId":"lesson-1","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""";

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        string route = $"{context.ApiDescription.HttpMethod} {context.ApiDescription.RelativePath}";
        switch (route)
        {
            case "GET loan-quotes/{id}":
                SetExample(operation, "200", QuoteExample);
                break;
            case "POST loan-quotes":
                SetBody(operation, CreateExample);
                SetExample(operation, "201", QuoteExample);
                break;
            case "POST test":
                SetBody(operation, TestBody);
                SetExample(operation, "200", TestExample);
                break;
            case "GET test/{requestId}":
                SetExample(operation, "200", TestExample);
                break;
            case "POST calculate-payment":
                SetBody(operation, PaymentBody);
                SetExample(operation, "200", PaymentExample);
                break;
        }
    }

    // The POST routes read their bodies by hand, so the page needs this to show a body to send.
    private static void SetBody(OpenApiOperation operation, string json)
    {
        operation.RequestBody = new OpenApiRequestBody
        {
            Required = true,
            Content = new Dictionary<string, IOpenApiMediaType>
            {
                ["application/json"] = new OpenApiMediaType { Example = JsonNode.Parse(json) },
            },
        };
    }

    private static void SetExample(OpenApiOperation operation, string code, string json)
    {
        // Responses are read through an interface with no setters, so the concrete class is used to set them.
        if (operation.Responses is null || !operation.Responses.TryGetValue(code, out var answer) || answer is not OpenApiResponse concrete)
        {
            return;
        }
        // Content can start out null, so the dictionary is created first.
        concrete.Content ??= new Dictionary<string, IOpenApiMediaType>();
        // The example can be set only on the concrete media type class, not on the interface.
        concrete.Content["application/json"] = new OpenApiMediaType { Example = JsonNode.Parse(json) };
    }
}
