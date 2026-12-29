# Testing with a Built Request

This step runs five checks on the function. Each check builds a request in code, calls the function, and compares the result with what it should be.

* A valid request returns 200.
* A valid request returns the monthly payment, 860.66.
* The request id is echoed in the answer.
* A negative amount returns 400.
* A body that isn't JSON returns 400.

Each check prints `PASS` or `FAIL`, and the step ends with a count. The checks call the function directly, so they test the function's code and the shared library. They don't test the host, the route, or the settings of a deployed function app. The Deployment Review: Azure Functions lesson covers those.

The C# checks call the answer logic with the body text. They don't build a request object, for the same reason as in What a Trigger Receives. The Python and JavaScript checks call the function itself.

The step uses the same function as The Function, so you can run it on its own.

## Try it

Choose Python in the lesson runner, then click **Run**. Five PASS lines should appear, followed by `5 of 5 checks passed`.

If you prefer a terminal, open PowerShell 7 in this step's folder and run:

```pwsh
$env:PYTHONPATH = "..\..\samples\python"
python main.py
```

## Check it automatically

The checks run every time you click **Run**. Each line shows PASS or FAIL, and the step exits with code 0 only when every check passes. In PowerShell 7, run `$LASTEXITCODE` after the command above. It should print `0`.

The complete files are on the Complete files page at the end of this step.
