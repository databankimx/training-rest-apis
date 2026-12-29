# Errors on Create in ASP.NET Core Minimal APIs

The create route works for a good body. This step checks the body in the same order as the MVC host, and each problem gets the contract's status code and message.

The complete files for this step are in the Complete files lesson after this one.

## The checks in the route

```csharp
if (!Requests.IsJson(request))
{
    return Answers.UnsupportedType();
}
var errors = new List<string>();
var body = await Requests.ReadBodyAsync(request, errors);
```

* A body that isn't JSON gets 415. `Requests.ReadBodyAsync` returns `null` for a body that isn't valid JSON or isn't an object, and adds the reason to `errors`.
* Each check adds to one `errors` list, so a body with two problems gets both messages.

## The term checks

`Requests.CheckTerms` adds "is required." for a missing term, "must be a number." for a term that isn't a number, and "must be a whole number." for a `TermMonths` with a fraction.

## The loan rules

```csharp
errors.AddRange(Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths));
if (errors.Count > 0)
{
    return Answers.Rejected(422, requestId, errors);
}
```

* A body with the right types can still break a loan rule. `Validation.ValidateTerms` comes from the shared sample, and the answer is 422 Unprocessable Entity.
* The 422 answer keeps the RequestId, so the caller can match the answer to its request.

## Check it

Send POST `/loan-quotes` with the body from the last step. You should get 201, as before.

Change `Amount` to `"ten thousand"`. You should get 400 with the message "Amount must be a number."

Change `Amount` to `-1`. You should get 422 with a message from the loan rules.
