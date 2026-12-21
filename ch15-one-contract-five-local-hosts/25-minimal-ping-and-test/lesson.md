# Ping and Test in ASP.NET Core Minimal APIs

Minimal APIs are the other way to write ASP.NET Core. There are no controller classes. Each route is one call to `MapGet` or `MapPost`, with the code for that route written beside it. This step starts the host with Ping and Test, the same two routes as the MVC host.

The complete files for this step are in the Complete files lesson after this one.

## Start the host

```csharp
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.PropertyNamingPolicy = null);
var app = builder.Build();
```

* `ConfigureHttpJsonOptions` sets how responses are written as JSON. Minimal APIs use camel case by default, so this line keeps `RequestId` as it is written in C#.
* `builder.Build()` makes the app, and the routes are added after it.

## Ping

```csharp
app.MapGet("/ping", () =>
{
    string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    return Results.Text($"{stamp} - Loan Calculator is online", "text/plain");
});
```

* `MapGet` takes the path and the code that answers it. The code here is a lambda, a short unnamed function.
* `Results.Text` sends text, with the content type you give.

## Test

```csharp
app.MapPost("/test", async (HttpRequest request) =>
{
    if (!Requests.IsJson(request))
    {
        return Answers.UnsupportedType();
    }
    // ...the body and RequestId checks follow.
});
```

* The lambda takes the `HttpRequest`, so it can read the headers and the body.
* Every path through the lambda returns an answer, so the lambda returns `IResult` in each case.

## Test by URL

```csharp
app.MapGet("/test/{requestId}", (string requestId) => Answers.Echo(requestId));
```

* `{requestId}` in the path is passed to the lambda by name, as it is in the MVC host.

## Check it

Send GET `/ping`. You should see a time stamp and the words "Loan Calculator is online."

Then send POST `/test` with this body:

```json
{ "RequestId": "step-1" }
```

The answer should echo `step-1` with `Success` set to true.
