# Ping and Test in ASP.NET Core MVC

ASP.NET Core MVC is the controller style of ASP.NET Core. You write a class that derives from `ControllerBase`, and each method with a route attribute answers one request. This step starts the host with Ping and Test, the same two routes you built in the other hosts.

The complete files for this step are in the Complete files lesson after this one.

## Start the host

```csharp
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
});

var app = builder.Build();
app.MapControllers();
```

* `AddControllers` registers the controller support. Nothing else is needed for the routes in this step.
* `PropertyNamingPolicy = null` sends the property names the way you wrote them in C#, such as `RequestId`. Without it, ASP.NET Core would change them to camel case.
* `MapControllers` connects every controller to its routes.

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
    // ...the body and RequestId checks follow.
}
```

* The method is `async` because it waits for the body to arrive, and it returns `Task<IActionResult>`.
* `Request` is the request being answered. The checks in `Requests` read the headers and the body.
* A body that isn't JSON gets the contract's 415 answer. The base class's `RejectUnsupportedType` builds it.

## Test by URL

```csharp
[HttpGet("test/{requestId}")]
public IActionResult TestByUrl(string requestId) => Answer(requestId);
```

* `{requestId}` is a placeholder in the route. ASP.NET Core passes its value to the method by name.

## Check it

Send GET `/ping`. You should see a time stamp and the words "Loan Calculator is online."

Then send POST `/test` with this body:

```json
{ "RequestId": "step-1" }
```

The answer should echo `step-1` with `Success` set to true.
