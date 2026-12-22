# The Message Shapes

Requests and responses are JSON objects. Each one is a type in your language, and the types share a common base. The base types carry the fields that every message has, so you write them once.

The shape is taught in each language's own terms: class inheritance in C#, a base class or a dataclass in Python, and a base class in JavaScript. The JSON is the same in all three.

## The request base

A request base has one field: `RequestId`, a string the caller chooses. The server doesn't interpret it. It hands the same value back in the response, so the caller can match each response to the request that produced it. Use something unique for each call.

A request that carries only the base looks like this:

```json
{
    "RequestId": "123ABC"
}
```

## The response base

A response base has three fields.

* `RequestId`, copied from the request.
* `Success`, which is `true` when the request worked and `false` when it didn't.
* `Errors`, an array of strings. Each string describes one problem. The array is empty when `Success` is `true`.

`RequestId` comes back whenever the request sent a request object, because it is how you check that a response answers the request you sent. A `GET` sends no request object, so its response has `Success` and `Errors` but no `RequestId`.

A successful response looks like this:

```json
{
    "RequestId": "123ABC",
    "Success": true,
    "Errors": []
}
```

A failed response, where two things were wrong with the request, looks like this:

```json
{
    "RequestId": "123ABC",
    "Success": false,
    "Errors": [
        "Amount must be greater than 0.",
        "TermMonths must be between 1 and 600."
    ]
}
```

Every problem gets reported, not just the first one. That way you can fix the whole request in one pass instead of discovering the second mistake after you've fixed the first.

## Why Errors is never null

`Errors` is always an array. When nothing went wrong, it's an empty array. It is never `null`, and it is never missing.

This is a deliberate choice, and it means you never write a null check before you loop over the errors or count them. The caller can always treat `Errors` as a list. The alternative saves a few characters in the response and costs a null check in every program that reads one, which is a bad trade. You'll see this rule again in every platform, and you can use it in any API you write yourself.

## The loan request

A loan request inherits from the request base and adds the three loan terms. The lesson "The Loan Terms and Their Limits" describes them. Here is one, as JSON:

```json
{
    "RequestId": "123ABC",
    "Amount": 10000,
    "AnnualRate": 0.06,
    "TermMonths": 12
}
```
