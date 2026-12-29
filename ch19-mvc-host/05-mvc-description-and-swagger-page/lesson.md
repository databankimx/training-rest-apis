# Swagger Page in ASP.NET Core MVC

A description tells a caller what the API does, which routes it has, and what each answer looks like. ASP.NET Core doesn't write one on its own, so this step adds Swashbuckle. It reads the routes and the attributes on each action, and it writes the description as JSON at `/openapi.json` and as a page you can read in a browser at `/docs`.

The complete files for this step are in the Complete files lesson after this one.

## Add the packages

Swashbuckle comes in as a NuGet package. Use the same package as in Describing the API, so the two descriptions match. The runner adds it for this step.

## Register the description

```csharp
using Microsoft.OpenApi;

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("openapi", new OpenApiInfo
    {
        Title = "Loan Calculator",
        Version = "1.0",
        Description = "Quotes for loans. Each quote has an Id, and you use that Id in its address.",
    });
});
```

* `AddEndpointsApiExplorer` lets Swashbuckle find the controller routes.
* `SwaggerDoc` names the description and gives it its title, version, and description. The title and description appear at the top of the Swagger page.

## Serve the description and the page

```csharp
app.MapControllers();
app.UseSwagger(options => options.RouteTemplate = "{documentName}.json");
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi.json", "Loan Calculator");
    options.RoutePrefix = "docs";
});
app.Run();
```

* `UseSwagger` serves the description at `/openapi.json`.
* `UseSwaggerUI` serves the page at `/docs`. The page reads the description from that address.

## The attributes on each action

```csharp
[HttpGet("loan-quotes/{id}")]
[ProducesResponseType(200)]
[ProducesResponseType(400)]
[ProducesResponseType(404)]
public IActionResult GetQuote(string id)
```

* `ProducesResponseType` tells Swashbuckle which answers the action can give. The page shows each status code under its route.
* The attributes describe the answers. They don't change what the action returns, so the behavior of each route stays the same.

## Try it

With the server running, open [http://localhost:5000/docs/index.html](http://localhost:5000/docs/index.html) in your browser. You should see the title, the description, and every route, including Ping and Test.

Then open [http://localhost:5000/openapi.json](http://localhost:5000/openapi.json). The `paths` part lists all five routes: `/ping`, `/test`, `/test/{requestId}`, `/loan-quotes`, and `/loan-quotes/{id}`.

## Check it automatically

With the server running, run `dotnet test` in a second pwsh window, or click the **Test** button in the lesson runner. The tests check that the description lists the five routes and that the Swagger page is served.
