# The Action Design

The action design doesn't keep anything. You call one action, `calculate-payment`, with the loan terms. The API answers with the payment and stores nothing.

## Calculating a payment

Send the same request you sent to the resource design, to `POST /calculate-payment`:

```json
{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}
```

The response has the response base and the result. It has no `Id`, because nothing was created:

```json
{"RequestId":"123ABC","Success":true,"Errors":[],"MonthlyPayment":860.66}
```

In PowerShell:

```pwsh
$body = @{ RequestId = "123ABC"; Amount = 10000; AnnualRate = 0.06; TermMonths = 12 } | ConvertTo-Json
Invoke-RestMethod -Uri http://localhost:5000/calculate-payment -Method Post -Body $body -ContentType "application/json"
```

## What the action design doesn't do

Ask the API for the same payment again, and it works the whole calculation out again. Nothing is remembered between calls. If you want to find a result later, the action design can't help you. That's the trade the design makes, and Chapters 16 and 17 depend on it.
