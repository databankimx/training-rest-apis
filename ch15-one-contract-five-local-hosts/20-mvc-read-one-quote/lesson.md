# Read One Quote in ASP.NET Core MVC

This step adds the controller that reads one quote. The quote's Id is in the address, and the action looks it up in the store.

The complete files for this step are in the Complete files lesson after this one.

## The route

```csharp
[HttpGet("loan-quotes/{id}")]
public IActionResult GetQuote(string id)
{
    Quote? quote = QuoteStore.Find(id);
    if (quote is null)
    {
        return Rejected(404, null, new List<string> { "No quote has that Id." });
    }
    return Ok(Answer(null, quote));
}
```

* `{id}` in the route is passed to the method by name, so the parameter has to be called `id`.
* `QuoteStore.Find` returns a `Quote`, or `null` when no quote has that Id. The `?` after `Quote` tells C# the result can be null.
* `Ok` sends the answer with a 200 status. `Rejected` comes from the base class and sends the 404 answer.

## The answer

```csharp
decimal totalPaid = Math.Round(quote.MonthlyPayment * quote.TermMonths, 2);
return new { RequestId = requestId, Success = true, Errors = new List<string>(), quote.Id, ... };
```

* An anonymous object has no class name. ASP.NET Core writes its properties as JSON, in the order you list them.
* The envelope comes first, then the quote's fields, then `TotalPaid`.

## The store

`QuoteStore.cs` holds the quotes the other hosts also use. It starts with the seed quote, so the route has a quote to return on the first request. It lasts only as long as the server runs.

## Check it

Send GET `/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7`. You should get the seed quote with `TotalPaid` of 10327.92.

Send the same request with an Id that doesn't exist, such as `00000000-0000-4000-8000-0000000000ff`. You should get 404 with the message "No quote has that Id."
