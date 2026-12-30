# Flask Console Harness

The Flask host answers the same contract as the others. This harness checks it from outside, the way a caller would. Like the FastAPI harness, it uses only the Python standard library.

The complete files for this step are in the Complete files lesson after this one.

## Start the host

Start the Flask host from its own project, the one from Deploying the Flask Host, in one pwsh window. Leave it running.

## Run the harness

In a second pwsh window, from the folder that holds `harness.py`:

```pwsh
python harness.py
```

You should see a PASS or a FAIL for each of the twelve checks, and a total at the end.

## The shape of a check

```python
def check_test_rejects_text():
    status, _, _ = send("POST", "/test", "RequestId=x", "text/plain")
    return expect_status(status, 415)
```

* A string body is sent as it is, so this check sends text that isn't JSON.
* The check compares the status with 415, the answer the contract gives for a body with the wrong Content-Type.

## The list of checks

The list pairs each name with its check. The `main` function runs them in order and keeps going after a failure, so you see every problem in one run.

## Read the exit code

`main` returns 0 when every check passes, and 1 when one fails.

## Connection errors

When the host isn't running, the request raises an error. The harness reports "could not reach the host" for that check.
