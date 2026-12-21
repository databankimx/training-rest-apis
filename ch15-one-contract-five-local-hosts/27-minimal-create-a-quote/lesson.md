# Create a Quote in ASP.NET Core Minimal APIs

This step adds the route that creates a quote. It reads the terms from the body, works out the monthly payment, stores the quote, and answers 201 with the address of the new quote in the `Location` header.

The complete files for this step are in the Complete files lesson after this one.

## The route

```csharp
app.MapPost("/loan-quotes", async (HttpRequest request) =>
{
    CreateBody body = (await JsonSerializer.DeserializeAsync<CreateBody>(request.Body))!;
    decimal payment = Payment.MonthlyPaymentFor(body.Amount, body.AnnualRate, body.TermMonths);
    Quote quote = QuoteStore.Add(body.Amount, body.AnnualRate, body.TermMonths, payment);
    return Results.Created($"/loan-quotes/{quote.Id}", Answers.ForQuote(body.RequestId, quote));
});
```

* `JsonSerializer.DeserializeAsync` reads the body into a `CreateBody` record. The `!` tells C# the result isn't null, because this step trusts the body.
* `Payment.MonthlyPaymentFor` comes from the shared sample, so the payment matches the other hosts.
* `Results.Created` sends a 201 status and sets the `Location` header from the address you pass in. Minimal APIs don't need a separate header line.

## The record

`CreateBody.cs` describes the shape of the body. The parameter names match the JSON names, so the serializer fills each one.

## Check it

Send POST `/loan-quotes` with this body:

```json
{ "RequestId": "lesson-create", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12 }
```

You should get 201. The answer holds the new quote with a `MonthlyPayment` of 860.66, and the response has a `Location` header that starts with `/loan-quotes/`.
