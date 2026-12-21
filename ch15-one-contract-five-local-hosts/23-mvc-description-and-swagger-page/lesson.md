# The Description and Swagger Page in ASP.NET Core MVC

ASP.NET Core doesn't describe its controllers on its own, so this step adds Swashbuckle. It reads the routes and the attributes on each action, and it builds the description and the Swagger page from them.

The complete files for this step are in the Complete files lesson after this one.

## Add Swashbuckle

Swashbuckle comes in as a NuGet package, `Swashbuckle.AspNetCore` version 11.0.1. The runner adds it for this step, the same as it did for the Chapter 14 steps.

## Register the description

```csharp
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("openapi", new OpenApiInfo { Title = "Loan Calculator", Version = "1.0", Description = "..." });
    options.OperationFilter<ExamplesFilter>();
    options.DocInclusionPredicate((name, api) => ...);
});
```

* `SwaggerDoc` names the description and gives it its title and version.
* `OperationFilter<ExamplesFilter>` runs the example filter on every operation. The filter adds the examples.
* `DocInclusionPredicate` keeps only the read-one and create routes, so the page shows the routes this step covers.

## The attributes on each action

```csharp
[HttpGet("loan-quotes/{id}")]
[ProducesResponseType(200)]
[ProducesResponseType(404)]
public IActionResult GetQuote(string id)
```

* `ProducesResponseType` tells Swashbuckle which answers the action can give. The create action lists 201, 400, 415 and 422 the same way.
* The attributes describe the answers. They don't change what the action returns.

## The examples

`ExamplesFilter.cs` adds the example quote to the read-one answer, and a request body with an example to the create action. The create action reads its body by hand, so Swashbuckle can't see the body on its own, and the filter gives it one.

## The Swagger page

```csharp
app.UseSwagger(options => options.RouteTemplate = "{documentName}.json");
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi.json", "Loan Quote API");
    options.RoutePrefix = "docs";
});
```

* `UseSwagger` serves the description at `/openapi.json`.
* `UseSwaggerUI` serves the page at `/docs`. The page reads the description from that address.

## Check it

Open `http://localhost:5000/docs` in your browser. You should see the title and the two loan quote routes. The ping and test routes shouldn't appear.

Open `http://localhost:5000/openapi.json`. The `paths` part should list only the read-one and create routes.
