# Errors on Create in ASP.NET Core MVC

The create route now checks the body before it does any work. A body that isn't JSON, or that has a wrong or missing term, gets an error answer that lists every problem.

The complete files for this step are in the Complete files lesson after this one.

## The order of the checks

1. The Content-Type must be JSON. Otherwise the answer is 415.
2. The body must be valid JSON, and it must be a JSON object. Otherwise the answer is 400.
3. The RequestId, if present, must be text that isn't blank. Otherwise the answer is 400.
4. Each term must be present and a number. Otherwise the answer is 400.
5. The rules must hold: the amount, the rate, and the term. Otherwise the answer is 400.

The contract sets this order, so every host gives the same answer to the same body.

## Check the shape first

```csharp
private static List<string> CheckTerms(JsonElement body)
{
    var errors = new List<string>();
    foreach (string name in new[] { "Amount", "AnnualRate", "TermMonths" })
    {
        if (!body.TryGetProperty(name, out var value))
        {
            errors.Add($"{name} is required.");
            continue;
        }
        if (value.ValueKind != JsonValueKind.Number)
        {
            errors.Add($"{name} must be a number.");
        }
        else if (name == "TermMonths" && !value.TryGetInt32(out _))
        {
            errors.Add("TermMonths must be a whole number.");
        }
    }
    return errors;
}
```

* The loop checks each term in the order the contract lists them.
* `TryGetProperty` returns false when the term is missing. The loop adds the message and moves on, so one missing term doesn't hide the others.
* `TryGetInt32` fails for a number with a fraction, such as 1.5, so the term must be a whole number.

## Check the rules

```csharp
errors = Validation.ValidateTerms(amount, annualRate, termMonths);
if (errors.Count > 0)
{
    return Rejected(400, requestId, errors);
}
```

* `Validation.ValidateTerms` comes from the shared library, the same file you copied in Copy the Shared Library. It adds every rule that fails to the list.
* The rules run only after the shapes are right, so a missing term never reaches the rule that would read it.

## Try it

With the server running, send a body with a bad term:

```pwsh
Invoke-WebRequest -Method Post -Uri http://localhost:5000/loan-quotes -ContentType "application/json" -Body '{"Amount":0,"AnnualRate":2,"TermMonths":1000}'
```

Every problem appears in the `Errors` list, and the status is 400. Try a body with the Content-Type set to `text/plain` as well, and you should get 415.

## Check it automatically

With the server running, run `dotnet test` in a second pwsh window, or click the **Test** button in the lesson runner. The tests cover 415, broken JSON, a JSON array, a missing term, a term that isn't a whole number, and a body where every rule fails.
