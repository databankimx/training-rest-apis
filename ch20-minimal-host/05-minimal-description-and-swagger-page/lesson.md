# The Description and Swagger Page in ASP.NET Core Minimal APIs

Swashbuckle builds the description from the routes the app maps, and it serves a Swagger UI page for them. A Minimal API doesn't have controller attributes to filter, so this step hides the routes you don't document with one call on each route.

The complete files for this step are in the Complete files lesson after this one.

## Register the description

```csharp
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("openapi", new OpenApiInfo { Title = "Loan Calculator", Version = "1.0", Description = "..." });
});
```

* `AddEndpointsApiExplorer` lets Swashbuckle find the routes the app maps.
* `SwaggerDoc` gives the description its title, version and description.

## Serve the description and the page

```csharp
app.UseSwagger(options => options.RouteTemplate = "{documentName}.json");
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi.json", "Loan Quote API");
    options.RoutePrefix = "docs";
});
```

* `UseSwagger` serves the description at `/openapi.json`.
* `UseSwaggerUI` serves the page at `/docs`, and it reads the description from that address.

## Hide the other routes

```csharp
app.MapGet("/ping", () => ...).ExcludeFromDescription();
```

* `ExcludeFromDescription` keeps a route out of the description and off the page. The ping, test and root routes use it, because this step covers only the loan quote routes.
* The MVC host gives the same result with `DocInclusionPredicate`, which filters the routes in one place. Minimal APIs filter route by route, next to each route.

## Examples

This step doesn't add examples to the description. The MVC and Flask steps add them, and the Minimal API version can get them the same way once the examples are settled for this host.

## Check it

Open `http://localhost:5000/docs` in your browser. You should see the title and the two loan quote routes. The ping and test routes shouldn't appear.

Open `http://localhost:5000/openapi.json`. The `paths` part should list only the read-one and create routes.
