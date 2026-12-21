# Read One Quote in ASP.NET Core Minimal APIs

This step adds the route that reads one quote. The quote's Id is in the address, and the lambda looks it up in the store.

The complete files for this step are in the Complete files lesson after this one.

## The route

```csharp
app.MapGet("/loan-quotes/{id}", (string id) =>
{
    Quote? quote = QuoteStore.Find(id);
    if (quote is null)
    {
        return Answers.Rejected(404, null, new List<string> { "No quote has that Id." });
    }
    return Results.Json(Answers.ForQuote(null, quote));
});
```

* `{id}` is passed to the lambda as `id`.
* `QuoteStore.Find` returns the quote, or `null` when no quote has that Id.
* `Results.Json` sends the answer as JSON with a 200 status.
* Both branches return `IResult`, so the lambda returns one type.

## The answer

`Answers.ForQuote` builds the envelope. The RequestId, Success and Errors come first, then the quote's fields, then `TotalPaid`. The same helper builds the answer for the create route in a later step.

## The store

`QuoteStore.cs` holds the quotes the other hosts use. It starts with the seed quote, and it lasts only as long as the server runs.

## Check it

Send GET `/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7`. You should get the seed quote with `TotalPaid` of 10327.92.

Send the same request with an Id that doesn't exist, such as `00000000-0000-4000-8000-0000000000ff`. You should get 404 with the message "No quote has that Id."
