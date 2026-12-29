# Ping and Test in ASP.NET Core MVC

ASP.NET Core MVC is the controller style of ASP.NET Core. You write a class that derives from `ControllerBase`, and each method with a route attribute answers one request. This step starts the host with Ping and Test, the same two routes you built in the other hosts.

The complete files for this step are in the Complete files lesson after this one.

## Start the host

```csharp
builder.WebHost.UseUrls("http://127.0.0.1:5000");

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
});

var app = builder.Build();
app.MapControllers();
app.Run();
```

* `UseUrls` sets the address the host listens on. It uses `127.0.0.1`, the same address the tests call.
* `AddControllers` registers the controller support. `MapControllers` connects every controller to its routes.
* `PropertyNamingPolicy = null` sends the property names the way you wrote them in C#, such as `RequestId`. Without it, ASP.NET Core changes them to camel case.

## The base controller

```csharp
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult Rejected(int status, string? requestId, List<string> errors) =>
        StatusCode(status, new ResponseBase { RequestId = requestId, Success = false, Errors = errors });
}
```

* `ControllerBase` is the class every MVC controller derives from. Deriving from `ApiControllerBase` adds the shared helpers to each controller.
* `Rejected` builds every error answer in one place, so each error has the same shape.
* `ResponseBase` is the envelope from the shared library. Its `RequestId` is left out of the answer when it is null.

## Ping

```csharp
[HttpGet("ping")]
public ContentResult Ping()
{
    string stamp = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    return Content($"{stamp} - Loan Calculator is online", "text/plain");
}
```

* `[HttpGet("ping")]` is the route attribute. It ties GET `/ping` to this method.
* `ContentResult` sends text, and `Content` builds it with the content type you give.
* `CultureInfo.InvariantCulture` keeps the date format the same on every computer.

## Test

```csharp
[HttpPost("test")]
public async Task<IActionResult> Test()
{
    if (!Requests.IsJson(Request))
    {
        return RejectUnsupportedType();
    }
    var errors = new List<string>();
    var body = await Requests.ReadBodyAsync(Request, errors);
    // The RequestId check and the answer follow.
}
```

* The method is `async` because it waits for the body to arrive. It returns `Task<IActionResult>`.
* A body that isn't JSON gets the 415 answer. `RejectUnsupportedType` builds it.
* `Requests` is a copy of the helper from Describing the API, so the checks match that code exactly.

## Test by URL

```csharp
[HttpGet("test/{requestId}")]
public IActionResult TestByUrl(string requestId) => Answer(requestId);
```

* `{requestId}` is a placeholder in the route. ASP.NET Core passes its value to the method by name.
* Both Test routes use the same `Answer` helper, so they always give the same answer.

## Try it

You can start the host in either of two ways:

* Run `dotnet run` in a pwsh window in your project folder.
* Click the **Start server** button in the lesson runner.

Then open [http://localhost:5000/ping](http://localhost:5000/ping) in your browser. You should see a time stamp and the words "Loan Calculator is online."

## Check it automatically

You can run the tests in either of two ways, with the server running:

* Run `dotnet test` in a second pwsh window in your project folder.
* Click the **Test** button in the lesson runner.
