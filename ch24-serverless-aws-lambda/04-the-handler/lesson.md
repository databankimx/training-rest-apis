# The Handler

This step writes the handler for the calculation action. It reads the body, checks the terms, calculates the payment, and returns the answer in the same shape as the calculation action in The Calculation as an Action.

The handler checks its input in this order:

```python
body = json.loads(event.get("body") or "{}")
```

* It parses the body from a string. A body that is not JSON gets a 400 answer.
* It checks that `Amount`, `AnnualRate` and `TermMonths` are present. A missing term gets a 400 answer.
* It runs the shared loan rules. A rule that fails, such as an amount of zero or less, gets a 400 answer, the same as a missing term.
* It calculates the payment with the shared library and returns a 200 answer.

The `respond` function builds every answer the same way, so each one has the same keys: `RequestId`, `Success`, `Errors`, and `MonthlyPayment` when the calculation works.

* The runner makes the shared library importable, so `loancalculator` imports work the same way as in the earlier samples.
* The step ends by calling the handler with the saved event and printing the status and the body.
* The C# version uses `APIGatewayProxyRequest` and `APIGatewayProxyResponse` from `Amazon.Lambda.APIGatewayEvents`.

The complete files are on the Complete files page at the end of this step.

## Try it

Choose Python in the lesson runner, then click **Run**. You should see the status `200` on the first line, and the JSON answer on the next line. The answer holds the request id, `Success` set to `true`, an empty `Errors` list, and the `MonthlyPayment` of 860.66.

If you prefer a terminal, open PowerShell 7 in this step's folder and run:

```pwsh
$env:PYTHONPATH = "..\..\samples\python"
python main.py
```

Then change the `Amount` in the saved event near the top of `main.py` to `-5`, and click **Run** again. The status should change to `400`, and the errors list should name the rule that failed.

## Check it automatically

This step has no automatic check. The step named Testing with a Saved Event runs the same handler through five checks.
