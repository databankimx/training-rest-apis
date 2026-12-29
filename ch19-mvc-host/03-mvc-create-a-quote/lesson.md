# Create a Quote in ASP.NET Core MVC

This step adds the action that creates a quote. It reads the terms from the body, works out the monthly payment, stores the quote, and answers 201 with the address of the new quote in the `Location` header.

The complete files for this step are in the Complete files lesson after this one.

## The action

```csharp
[HttpPost("loan-quotes")]
public async Task<IActionResult> CreateQuote()
{
    CreateBody body = (await JsonSerializer.DeserializeAsync<CreateBody>(Request.Body))!;
    decimal payment = Payment.MonthlyPaymentFor(body.Amount, body.AnnualRate, body.TermMonths);
    Quote quote = QuoteStore.Add(body.Amount, body.AnnualRate, body.TermMonths, payment);
    Response.Headers["Location"] = $"/loan-quotes/{quote.Id}";
    return StatusCode(201, Answer(body.RequestId, quote));
}
```

* `JsonSerializer.DeserializeAsync` reads the body into a `CreateBody` record. The `!` after it tells C# the result isn't null, because this step trusts the body. The next step checks it.
* `Payment.MonthlyPaymentFor` comes from the shared sample, so the payment matches the other hosts.
* `Response.Headers["Location"]` sets the header that tells the caller where the new quote lives.
* `StatusCode(201, ...)` sends the 201 status. `Ok` would send 200, which is the wrong answer for a create.

## The record

```csharp
public sealed record CreateBody(string RequestId, decimal Amount, decimal AnnualRate, int TermMonths);
```

* A record with a constructor is a short way to describe a body's shape. The JSON names match the parameter names, so the serializer fills each one.

## The Location header

The `Location` header tells the caller where the new quote lives. The caller can then read it with GET, the same way it read the seed quote in the last step.

## Check it

Send POST `/loan-quotes` with this body:

```json
{ "RequestId": "lesson-create", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12 }
```

You should get 201. The answer holds the new quote with a `MonthlyPayment` of 860.66, and the response has a `Location` header that starts with `/loan-quotes/`.
