# Read One Quote in ASP.NET Core MVC

This step adds the route that reads one quote. The address names the quote by its Id, and the answer holds the quote's fields and its `TotalPaid`.

The complete files for this step are in the Complete files lesson after this one.

## The store

```csharp
public static Quote? Find(string id) => quotes.TryGetValue(id, out var quote) ? quote : null;
```

* The store holds the quotes in memory. It loads the seed quotes when the host starts.
* `Find` returns the quote with that Id, or `null` when there isn't one.
* The store is static, so every controller shares the same quotes.

## The read-one route

```csharp
[HttpGet("loan-quotes/{id}")]
public IActionResult GetQuote(string id)
{
    string? requestId = null;
    if (Request.Query.TryGetValue("RequestId", out var values))
    {
        requestId = values.ToString();
        if (string.IsNullOrWhiteSpace(requestId))
        {
            return Rejected(400, null, new List<string> { "RequestId must be text that isn't blank." });
        }
    }
    Quote? quote = QuoteStore.Find(id);
    if (quote is null)
    {
        return Rejected(404, requestId, new List<string> { $"No quote has the Id {id}." });
    }
    return StatusCode(200, Answer(requestId, quote));
}
```

* A GET has no body, so the RequestId comes from the query string. It is optional here, so the route works without it.
* A RequestId that is present but blank gets a 400 with its message.
* A missing quote gets a 404, and the answer names the Id it looked for.

## The answer

```csharp
answer["TotalPaid"] = Math.Round(quote.MonthlyPayment * quote.TermMonths, 2);
```

* `TotalPaid` is the monthly payment times the number of months, rounded to the cent. The store doesn't keep it, so the answer works it out each time.
* `Answer` builds the same fields for every quote route, so a caller always sees one shape.

## Try it

With the server running, open [http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7](http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7) in your browser. You should see the seed quote with a `TotalPaid` of 10327.92.

Then open [http://localhost:5000/loan-quotes/no-such-id](http://localhost:5000/loan-quotes/no-such-id). You should see a 404 answer that names the Id.

## Check it automatically

With the server running, run `dotnet test` in a second pwsh window, or click the **Test** button in the lesson runner. The tests cover the seed quote, the echoed RequestId, the blank RequestId, and the 404.
