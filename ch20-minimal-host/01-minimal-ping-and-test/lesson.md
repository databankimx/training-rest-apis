# Ping and Test in Minimal APIs

Minimal APIs put each route next to its code. This step starts the host with Ping and Test, the same two routes you built in the other hosts.

The complete files for this step are in the Complete files lesson after this one.

## Start the host

```csharp
builder.WebHost.UseUrls("http://127.0.0.1:5000");
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.PropertyNamingPolicy = null);

var app = builder.Build();
```

* `UseUrls` sets the address the host listens on. It uses `127.0.0.1`, the same address the tests call.
* `ConfigureHttpJsonOptions` changes how the JSON is written. `PropertyNamingPolicy = null` keeps names such as `RequestId` exactly as written in C#.
* `builder.Build()` turns the settings into the app. The routes come after this line.

## Ping

```csharp
app.MapGet("/ping", () =>
{
    string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    return Results.Text($"{stamp} - Loan Calculator is online", "text/plain");
});
```

* `MapGet` ties GET `/ping` to the code in the lambda, which is the function after the comma.
* `Results.Text` sends text with the content type you give.
* `CultureInfo.InvariantCulture` keeps the date format the same on every computer.

## Test

```csharp
app.MapPost("/test", async (HttpRequest request) =>
{
    if (!Requests.IsJson(request))
    {
        return Answers.UnsupportedType();
    }
    // The body and RequestId checks follow.
});
```

* The lambda is `async` because it waits for the body to arrive.
* A body that isn't JSON gets the 415 answer, built by `Answers.UnsupportedType`.
* `Requests` is a copy of the helper from Describing the API, so the checks match that code exactly.

## Test by URL

```csharp
app.MapGet("/test/{requestId}", (string requestId) => Answers.Echo(requestId));
```

* `{requestId}` is a placeholder in the route. Minimal APIs pass its value to the lambda by name.
* Both Test routes use `Answers.Echo`, so they always give the same answer.

## Try it

You can start the host in either of two ways:

* Run `dotnet run` in a pwsh window in your project folder.
* Click the **Start server** button in the lesson runner.

Then open [http://localhost:5000/ping](http://localhost:5000/ping) in your browser. You should see a time stamp and the words "Loan Calculator is online."

## Check it automatically

You can run the tests in either of two ways, with the server running:

* Run `dotnet test` in a second pwsh window in your project folder.
* Click the **Test** button in the lesson runner.
