# FastAPI Console Harness

The FastAPI host from Chapter 15 answers the same contract as the other hosts. This harness checks it from outside, using only the Python standard library, so there is nothing to install.

The complete files for this step are in the Complete files lesson after this one.

## Start the host

Start the FastAPI host from its Chapter 15 project in one terminal:

```pwsh
python -m ch15_reference_server.app
```

## Run the harness

In a second terminal, from the folder that holds `harness.py`:

```pwsh
python harness.py
```

You should see a PASS or a FAIL for each of the twelve checks, and a total at the end.

## The shape of a check

```python
def check_create_rejects_rule():
    status, _, _ = send("POST", "/loan-quotes", {"RequestId": "harness-create", "Amount": -1, "AnnualRate": 0.06, "TermMonths": 12})
    return expect_status(status, 422)
```

* `send` uses `urllib`, which comes with Python. A body that is a dictionary is sent as JSON.
* `urllib` raises an error for a 4xx or 5xx answer. `send` catches it and returns the status and the body, so the check can read them.
* A check returns `None` when it passes, and a message when it fails.

## The list of checks

`CHECKS` pairs each name with its check. The loop runs every check and prints one line for each.

## Read the exit code

`main` returns 0 when every check passes and 1 when one fails. `raise SystemExit(main())` passes that number to the terminal.

## Connection errors

When the host isn't running, `urllib` raises an `OSError`. The harness catches it, so you see "could not reach the host" rather than a stack trace.
