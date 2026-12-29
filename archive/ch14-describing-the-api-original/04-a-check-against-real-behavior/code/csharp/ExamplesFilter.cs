using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace LoanCalculator.Ch01.ReferenceServer;

// Adds an example to the read-one route's 200 response, and a request body with an example to the create route.
public sealed class ExamplesFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.ApiDescription.HttpMethod == "POST" && context.ApiDescription.RelativePath == "loan-quotes")
        {
            AddCreateBody(operation);
            return;
        }
        if (context.ApiDescription.HttpMethod != "GET" || context.ApiDescription.RelativePath != "loan-quotes/{id}")
        {
            return;
        }
        if (operation.Responses is null || !operation.Responses.TryGetValue("200", out var answer) || answer.Content is null)
        {
            return;
        }
        // The example can be set only on the concrete media type class, not on the interface it is read through.
        if (!answer.Content.TryGetValue("application/json", out var media) || media is not OpenApiMediaType concrete)
        {
            return;
        }
        concrete.Example = new JsonObject
        {
            ["Id"] = "7c9e6679-7425-40de-944b-e07fc1f90ae7",
            ["Amount"] = 10000,
            ["AnnualRate"] = 0.06,
            ["TermMonths"] = 12,
            ["MonthlyPayment"] = 860.66,
            ["TotalPaid"] = 10327.92,
            ["Status"] = "Open",
        };
    }

    // The create route reads its body by hand, so the page needs this to show a body to send.
    private static void AddCreateBody(OpenApiOperation operation)
    {
        // Content starts out null, so the dictionary is created with the body.
        var body = new OpenApiRequestBody
        {
            Required = true,
            Content = new Dictionary<string, IOpenApiMediaType>
            {
                ["application/json"] = new OpenApiMediaType
                {
                    Example = new JsonObject
                    {
                        ["RequestId"] = "lesson-1",
                        ["Amount"] = 10000,
                        ["AnnualRate"] = 0.06,
                        ["TermMonths"] = 12,
                    },
                },
            },
        };
        operation.RequestBody = body;
    }
}
