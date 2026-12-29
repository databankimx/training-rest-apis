using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace LoanCalculator.Ch01.ReferenceServer;

// Documents the headers the quote routes read and send. A header the route reads is a request parameter. A header it sends is a response header.
public sealed class HeadersFilter : IOperationFilter
{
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
            AddReadHeaders(operation, "200");
        }
        else if (method == "GET" && bare == "loan-quotes")
        {
            AddReadHeaders(operation, "200");
        }
    }

    private static void AddRequestHeader(OpenApiOperation operation, string name, string description)
    {
        operation.Parameters ??= new List<IOpenApiParameter>();
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = name,
            In = ParameterLocation.Header,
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
