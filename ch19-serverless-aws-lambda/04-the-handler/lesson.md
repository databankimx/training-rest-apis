# The Handler

This step writes the handler for the calculation action. It reads the body, checks the terms, calculates the payment, and returns the answer in the same shape as Chapter 8.

The handler checks its input in this order:

```python
body = json.loads(event.get("body") or "{}")
```

* It parses the body from a string. A body that is not JSON gets a 400 answer.
* It checks that `Amount`, `AnnualRate` and `TermMonths` are present. A missing term gets a 400 answer.
* It runs the shared loan rules. A rule that fails, such as an amount of zero or less, gets a 422 answer, which API Gateway reports as Unprocessable Entity.
* It calculates the payment with the shared library and returns a 200 answer.

The `respond` function builds every answer the same way, so each one has the same keys: `RequestId`, `Success`, `Errors`, and `MonthlyPayment` when the calculation works.

* The library is copied into the step's run folder, so `loancalculator` imports work the same way as in the other chapters.
* The step ends by calling the handler with the saved event and printing the status and the body.
* The C# version uses `APIGatewayProxyRequest` and `APIGatewayProxyResponse` from `Amazon.Lambda.APIGatewayEvents`.

The complete files are in the "Complete files" sub-lesson below.
