# FastAPI Console Harness

The FastAPI host answers the same contract as the others. This harness checks it from outside, the way a caller would. It uses only the Python standard library, so there is nothing to install.

The complete files for this step are in the Complete files lesson after this one.

## Start the host

Start the FastAPI host from its own project, the one from Deploying the FastAPI Host, in one pwsh window. Leave it running.

## Run the harness

In a second pwsh window, from the folder that holds `harness.py`:

```pwsh
python harness.py
```

You should see a PASS or a FAIL for each of the twelve checks, and a total at the end.

## The shape of a check

```python
def check_create_rejects_rule():
    status, _, _ = send("POST", "/loan-quotes", {"RequestId": "harness-create", "Amount": -1, "AnnualRate": 0.06, "TermMonths": 12})
    return expect_status(status, 400)
```

* `send` makes one request and returns the status, the text, and the Location header.
* `expect_status` returns `None` when the status matches, and a message when it doesn't. A check returns `None` when it passes.
* Each check reads one answer, so a FAIL names the part that is wrong.

## The list of checks

```python
CHECKS = [
    ("ping answers with the online text", check_ping),
    # ...
]
```

* The list pairs each name with its check. The `main` function runs them in order, and it keeps going after a failure.

## Read the exit code

`main` returns 0 when every check passes, and 1 when one fails. The file ends by passing that number to `sys.exit`, so a script can read it.

## Connection errors

When the host isn't running, the request raises an error. The harness catches it and prints "could not reach the host" for that check, so a stopped host is easy to tell from a wrong answer.
