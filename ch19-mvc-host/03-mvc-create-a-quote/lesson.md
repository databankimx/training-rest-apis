# Create a Quote in ASP.NET Core MVC

This step adds the route that creates a quote. A caller sends the loan terms in a JSON body, and the host calculates the payment, stores the quote, and answers 201 Created with a `Location` header that gives the address of the new quote.

This step trusts the body once it is a JSON object. A body with wrong or missing terms isn't refused with a clear answer yet. That comes in the next step, so you can see the happy path first.

The complete files for this step are in the Complete files lesson after this one.

## The create route

```csharp
[HttpPost("loan-quotes")]
public async Task<IActionResult> CreateQuote()
{
    var (body, requestId, error) = await ReadRequest();
    if (error is not null)
    {
        return error;
    }
    JsonElement terms = body!.Value;
    decimal amount = terms.GetProperty("Amount").GetDecimal();
    decimal annualRate = terms.GetProperty("AnnualRate").GetDecimal();
    int termMonths = terms.GetProperty("TermMonths").GetInt32();
    decimal payment = Payment.MonthlyPaymentFor(amount, annualRate, termMonths);
    Quote quote = QuoteStore.Add(amount, annualRate, termMonths, payment);
    Response.Headers.Location = $"/loan-quotes/{quote.Id}";
    return StatusCode(201, Answer(requestId, quote));
}
```

* `[HttpPost("loan-quotes")]` ties POST `/loan-quotes` to this method.
* `ReadRequest` reads the JSON body and the optional RequestId. It returns the error answer itself when the body is wrong.
* `Payment.MonthlyPaymentFor` is the calculator from the shared library. It works out the monthly payment.
* `QuoteStore.Add` saves the quote. The store makes the Id and sets the status to Open.

## The Location header

```csharp
Response.Headers.Location = $"/loan-quotes/{quote.Id}";
```

A caller that creates a quote needs to know where to find it. The `Location` header gives that address, so the caller doesn't have to build it. The status is 201 Created, which tells the caller the quote now exists.

## Try it

With the server running, send a POST to `/loan-quotes` with this body. The PowerShell command below does that, and prints the status and the Location header:

```pwsh
$response = Invoke-WebRequest -Method Post -Uri http://localhost:5000/loan-quotes -ContentType "application/json" -Body '{"RequestId":"step-3","Amount":10000,"AnnualRate":0.06,"TermMonths":12}'
$response.StatusCode
$response.Headers['Location']
```

The status should be 201, the Location should start with `/loan-quotes/`, and the body should have `MonthlyPayment` 860.66.

## Check it automatically

With the server running, run `dotnet test` in a second pwsh window, or click the **Test** button in the lesson runner. The tests check the 201 answer, the Location header, and that the new quote can be read back.
