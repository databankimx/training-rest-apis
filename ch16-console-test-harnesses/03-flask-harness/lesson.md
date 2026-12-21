# Flask Console Harness

The Flask host from Chapter 15 answers the same contract as the other hosts. This harness is the same kind of program as the FastAPI one, and it checks the Flask host from outside. The contract is the same, so the checks are the same.

The complete files for this step are in the Complete files lesson after this one.

## Start the host

Start the Flask host from its Chapter 15 project in one terminal:

```pwsh
python -m ch15_reference_server.app
```

## Run the harness

In a second terminal, from the folder that holds `harness.py`:

```pwsh
python harness.py
```

You should see a PASS or a FAIL for each of the twelve checks.

## What is the same and what differs

* The checks don't change between hosts. The requests and the expected answers are the contract, so a harness that passes on one host should pass on every host.
* The Flask host answers `/test/` with a trailing slash as 404. The harness doesn't send that, but a check written for it would show the difference.
* The Flask host's description lists the loan quote routes only. The last check reads the title from it, which is the same on every host.

## Read the exit code

`main` returns 0 when every check passes and 1 when one fails.
