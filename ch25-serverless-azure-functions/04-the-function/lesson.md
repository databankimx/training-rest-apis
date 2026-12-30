# The Function

This step writes the function. It reads the body, checks the terms, calculates the payment with the shared library, and returns the answer in the same shape as the calculation action.

The function checks its input in this order:

* It reads the body as JSON. A body that isn't JSON gets a 400 answer.
* It checks that `Amount`, `AnnualRate` and `TermMonths` are present. A missing term gets a 400 answer.
* It runs the shared loan rules. A rule that fails, such as an amount of zero or less, gets a 400 answer.
* It calculates the payment with the shared library and returns a 200 answer.

Every answer goes through one helper, `respond`, so each one has the same keys: `RequestId`, `Success`, `Errors`, and `MonthlyPayment` when the calculation works.

The HTTP trigger is declared in the code. In Python it is the `@app.route` decorator. In JavaScript it is the `app.http` call. The trigger names the route, the method and the authorization level, so no separate settings file is needed for these samples.

The step ends by calling the function with a request built in code, and printing the status and the body. The runner makes the shared library importable, so the imports work the same way as in the earlier samples.

## Try it

Choose Python in the lesson runner, then click **Run**. You should see the status `200` on the first line, and the JSON answer on the next line.

If you prefer a terminal, open PowerShell 7 in this step's folder and run:

```pwsh
$env:PYTHONPATH = "..\..\samples\python"
python main.py
```

Then change the `Amount` in the request near the bottom of `main.py` to `-5`, and click **Run** again. The status should change to `400`. The JavaScript version may print a warning that the package is in test mode. That is expected, because the step runs without the Azure Functions host.

## Check it automatically

This step has no automatic check. The step named Testing with a Built Request runs five checks on this function.

The complete files are on the Complete files page at the end of this step.
