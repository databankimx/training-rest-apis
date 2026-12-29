# Testing with a Saved Event

A handler can be tested without a server and without AWS. You call it with an event, check the response, and do not need API Gateway. This is an in-process test. It checks the handler's own code, and it leaves out what API Gateway and AWS add. Step 06 covers what that means.

Each check calls the handler with one event and compares the answer with what it should be:

```python
check("a loan rule answers 422", handler({"body": json.dumps({"Amount": -5, "AnnualRate": 0.06, "TermMonths": 12})}, None)["statusCode"] == 422)
```

* Each check prints PASS or FAIL, followed by its name.
* The run prints a count, such as "5 of 5 checks passed".
* The step exits with a failure code when a check fails, so a script or a build can notice it.
* The five checks cover valid terms, the payment amount, a loan rule, a missing term, and text that is not JSON.

Run the step. Five PASS lines should appear, and the count should read "5 of 5".

The complete files are in the "Complete files" sub-lesson below.
