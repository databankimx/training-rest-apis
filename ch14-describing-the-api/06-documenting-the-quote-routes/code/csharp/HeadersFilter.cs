using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace LoanCalculator.Ch01.ReferenceServer;

// Documents the headers and query values the quote routes read, and the headers they send. A header or query value the route reads is a request parameter. A header it sends is a response header.
public sealed class HeadersFilter : IOperationFilter
{
    // The query values the list route reads. Each one is described once, here.
    private static readonly (string Name, string Description)[] ListQueries =
    {
        ("sort", "The field to order by: Id, Amount, AnnualRate, TermMonths, or MonthlyPayment. A leading - sorts descending."),
        ("page", "The page to answer, counting from 1."),
        ("pageSize", "How many quotes a page holds, from 1 to 100."),
        ("after", "The Id of the last quote you saw. Use it instead of page, and sort only by Id."),
        ("Status", "Open or Accepted."),
        ("TermMonths", "Only the quotes with this term, in months."),
        ("AmountMin", "Only the quotes at or above this amount."),
        ("AmountMax", "Only the quotes at or below this amount."),
        ("fields", "The fields to show, separated by commas. Id always shows. Version 2 uses PaymentAmount for the payment."),
    };

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        string path = context.ApiDescription.RelativePath ?? "";
        string method = context.ApiDescription.HttpMethod ?? "";
        // Only the versioned quote routes are described. The version prefix is the first three characters, such as v1/.
        if (!(path.StartsWith("v1/loan-quotes") || path.StartsWith("v2/loan-quotes")))
        {
            return;
        }
        string bare = path[3..];
        if (method == "POST" && bare == "loan-quotes")
        {
            AddRequestHeader(operation, "X-Client-Id", "Names the caller for the create limit. The limit is 20 creates per client in 60 seconds.");
            AddRequestHeader(operation, "Idempotency-Key", "Makes a retry safe. A retry with the same key gets the first answer back.");
        }
        else if (method == "POST" && bare == "loan-quotes/{id}/acceptance")
        {
            AddRequestHeader(operation, "Idempotency-Key", "Makes a retry safe. A retry with the same key gets the first answer back.");
            AddRequestHeader(operation, "If-Match", "The ETag of the quote you expect. If the quote has changed, the answer is 412.");
        }
        else if (method == "GET" && bare == "loan-quotes/{id}")
        {
            AddRequestHeader(operation, "If-None-Match", "The ETag of the copy you hold. If it still matches, the answer is 304 with no body.");
            AddRequestQuery(operation, "RequestId", "An optional id, sent back in the answer.");
            AddReadHeaders(operation, "200");
        }
        else if (method == "GET" && bare == "loan-quotes")
        {
            foreach (var (name, description) in ListQueries)
            {
                AddRequestQuery(operation, name, description);
            }
            AddReadHeaders(operation, "200");
        }
        else if (method == "DELETE" && bare == "loan-quotes/{id}")
        {
            AddRequestQuery(operation, "RequestId", "An optional id, sent back in the answer.");
        }
    }

    private static void AddRequestHeader(OpenApiOperation operation, string name, string description)
    {
        AddParameter(operation, name, ParameterLocation.Header, description);
    }

    private static void AddRequestQuery(OpenApiOperation operation, string name, string description)
    {
        AddParameter(operation, name, ParameterLocation.Query, description);
    }

    private static void AddParameter(OpenApiOperation operation, string name, ParameterLocation location, string description)
    {
        operation.Parameters ??= new List<IOpenApiParameter>();
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = name,
            In = location,
            Required = false,
            Description = description,
        });
    }

    // A read answer says how long to keep the copy, which tag it has, and which request header it depends on.
    private static void AddReadHeaders(OpenApiOperation operation, string code)
    {
        // Responses are read through an interface with no setters, so the concrete class is used to set them.
        if (operation.Responses is null || !operation.Responses.TryGetValue(code, out var answer) || answer is not OpenApiResponse concrete)
        {
            return;
        }
        concrete.Headers ??= new Dictionary<string, IOpenApiHeader>();
        concrete.Headers["ETag"] = new OpenApiHeader { Description = "The tag of this copy, in quotation marks." };
        concrete.Headers["Cache-Control"] = new OpenApiHeader { Description = "How long a cache may keep this copy." };
        concrete.Headers["Vary"] = new OpenApiHeader { Description = "The request header this answer depends on: API-Version." };
    }
}
