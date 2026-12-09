# The Resource Design

The resource design keeps quotes. A quote is a record of one calculation, with an `Id` you can use to find it again.

## Creating a quote

Send the loan terms to `POST /loan-quotes`. The request is the request base and the three loan terms from Chapter 0:

```json
{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}
```

A successful create answers `201 Created`, with a `Location` header that names the new quote. The body is the full quote, along with the response fields from Chapter 0:

```
HTTP/1.1 201 Created
Location: /loan-quotes/3f2a9c1e-8b7d-4e6a-9f10-2c5d8e7b1a44
Content-Type: application/json; charset=utf-8

{"RequestId":"123ABC","Success":true,"Errors":[],"Id":"3f2a9c1e-8b7d-4e6a-9f10-2c5d8e7b1a44","Amount":10000,"AnnualRate":0.06,"TermMonths":12,"MonthlyPayment":860.66}
```

The `Id` is a GUID. Each quote gets its own, and no two quotes share one. Because the request sent a request object, the response includes its `RequestId`.

In PowerShell, create a quote and keep its `Id`:

```pwsh
$body = @{ RequestId = "123ABC"; Amount = 10000; AnnualRate = 0.06; TermMonths = 12 } | ConvertTo-Json
$quote = Invoke-RestMethod -Uri http://localhost:5000/loan-quotes -Method Post -Body $body -ContentType "application/json"
$quote.Id
```

## Reading a quote back

Send `GET /loan-quotes/{id}`, using the `Id` you were given. A `GET` sends no request object, so the response has no `RequestId`:

```pwsh
Invoke-RestMethod -Uri "http://localhost:5000/loan-quotes/$($quote.Id)"
```

The body holds the same quote fields as the create response, with `Success` and `Errors`. The `MonthlyPayment` is the same 860.66.

## The rest of the resource design

The design also lists quotes, reads a quote's payment schedule, changes a quote's terms, and deletes a quote. Those endpoints are in the Chapter 0 specification. This chapter doesn't use them yet, and later chapters build each one.
