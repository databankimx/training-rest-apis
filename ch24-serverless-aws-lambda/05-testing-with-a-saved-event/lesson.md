# Testing with a Saved Event

A handler can be tested without a server and without AWS. You call it with an event, check the response, and do not need API Gateway. This is an in-process test. It checks the handler's own code, and it leaves out what API Gateway and AWS add. Deployment Review: AWS Lambda covers what that means.

Each check calls the handler with one event and compares the answer with what it should be:

```python
check("a loan rule answers 400", handler({"body": json.dumps({"Amount": -5, "AnnualRate": 0.06, "TermMonths": 12})}, None)["statusCode"] == 400)
```

* Each check prints PASS or FAIL, followed by its name.
* The run prints a count, such as "5 of 5 checks passed".
* The step exits with a failure code when a check fails, so a script or a build can notice it.
* The five checks cover valid terms, the payment amount, a loan rule, a missing term, and text that is not JSON.

## Try it

Choose Python in the lesson runner, then click **Run**. Five PASS lines should appear, followed by the count `5 of 5 checks passed`.

If you prefer a terminal, open PowerShell 7 in this step's folder and run:

```pwsh
$env:PYTHONPATH = "..\..\samples\python"
python main.py
```

## Check it automatically

The checks run every time you click **Run**. Each line shows PASS or FAIL, and the step exits with code 0 only when every check passes. To see the exit code in PowerShell 7, run the command above and then this line:

```pwsh
$LASTEXITCODE
```

It should print `0`. Change one expected value in a check, run the step again, and you should see a FAIL line and a nonzero exit code.
