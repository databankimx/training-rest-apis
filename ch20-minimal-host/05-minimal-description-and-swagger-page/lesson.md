# Swagger Page in Minimal APIs

A description tells a caller what the API does, which routes it has, and what each answer looks like. Minimal APIs don't write one on their own, so this step adds Swashbuckle. It reads the metadata on each route, and it writes the description as JSON at `/openapi.json` and as a page you can read in a browser at `/docs`.

The complete files for this step are in the Complete files lesson after this one.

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

* `AddEndpointsApiExplorer` lets Swashbuckle find the routes.
* `SwaggerDoc` names the description and gives it its title, version, and description. The title and description appear at the top of the Swagger page.

## Describe each route

```csharp
app.MapGet("/loan-quotes/{id}", (string id, HttpRequest request) => { /* ... */ })
    .WithSummary("Read one loan quote by its Id")
    .Produces(200)
    .Produces(400)
    .Produces(404);
```

* `WithSummary` gives the route the words the page shows for it.
* `Produces` tells Swashbuckle which status codes the route can give. The page shows each one under its route.
* The lambda is unchanged. The metadata describes it and doesn't change what it returns.

## Serve the description and the page

```csharp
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

## Try it

With the server running, open [http://localhost:5000/docs/index.html](http://localhost:5000/docs/index.html) in your browser. You should see the title, the description, and every route, including Ping and Test.

Then open [http://localhost:5000/openapi.json](http://localhost:5000/openapi.json). The `paths` part lists all five routes: `/ping`, `/test`, `/test/{requestId}`, `/loan-quotes`, and `/loan-quotes/{id}`.

## Check it automatically

With the server running, run `dotnet test` in a second pwsh window, or click the **Test** button in the lesson runner. The tests check that the description lists the five routes and that the Swagger page is served.
