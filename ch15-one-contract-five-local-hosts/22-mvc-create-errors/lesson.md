# Errors on Create in ASP.NET Core MVC

The create action works for a good body. This step checks the body first, in the same order as the other hosts, and answers each problem with the contract's status code and message.

The complete files for this step are in the Complete files lesson after this one.

## Check the content type

```csharp
if (!Requests.IsJson(Request))
{
    return RejectUnsupportedType();
}
```

* A body that isn't JSON gets 415. The base class builds the answer.

## Read the body and the RequestId

```csharp
var errors = new List<string>();
var body = await Requests.ReadBodyAsync(Request, errors);
if (body is null)
{
    return Rejected(400, null, errors);
}
string? requestId = Requests.ReadRequestId(body.Value, errors);
```

* `ReadBodyAsync` returns `null` for a body that isn't valid JSON or isn't an object, and adds the reason to `errors`.
* `ReadRequestId` checks the RequestId. A missing one adds its message to the same list.
* Every check adds to one `errors` list, so a body with two problems gets both messages in one answer.

## Check the terms

```csharp
private static List<string> CheckTerms(JsonElement body)
```

* A missing term adds "is required." A term that isn't a number adds "must be a number."
* `TryGetInt32` fails for a fraction, which gives "TermMonths must be a whole number."

## Check the loan rules

```csharp
errors.AddRange(Validation.ValidateTerms(loan.Amount, loan.AnnualRate, loan.TermMonths));
if (errors.Count > 0)
{
    return Rejected(422, requestId, errors);
}
```

* A body with the right types can still break a loan rule. `Validation.ValidateTerms` comes from the shared sample, and the answer is 422 Unprocessable Entity.
* The 422 answer keeps the RequestId, so the caller can match the answer to its request.

## Check it

Send POST `/loan-quotes` with the body from the last step. You should get 201, as before.

Change `Amount` to `"ten thousand"`. You should get 400 with the message "Amount must be a number."

Change `Amount` to `-1`. You should get 422 with a message from the loan rules.
