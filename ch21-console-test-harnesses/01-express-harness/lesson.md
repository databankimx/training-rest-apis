# Express Console Harness

The Express host answers the same contract as the others. This harness checks it from outside, the way a caller would. It sends each request, reads the answer, and prints one line for each check.

The complete files for this step are in the Complete files lesson after this one.

## Start the host

Start the Express host from its own project, the one from Deploying the Express Host, in one pwsh window:

```pwsh
node server.js
```

Leave it running. The harness sends its requests to that host.

## Run the harness

In a second pwsh window, from the folder that holds `harness.js`:

```pwsh
node harness.js
```

You should see a PASS or a FAIL for each of the twelve checks, and a total at the end.

## The shape of a check

```javascript
async function checkCreateRejectsRule() {
  return expectStatus((await send("POST", "/loan-quotes", { RequestId: "harness-create", Amount: -1, AnnualRate: 0.06, TermMonths: 12 })).status, 400);
}
```

* A check sends a request and compares the answer with what the contract says it should be.
* A check returns `null` when it passes. When it fails, it returns the reason, and the harness prints it after the FAIL.
* `expectStatus` builds the message for a status code, so each check reads in one line.

## The list of checks

```javascript
const checks = [
  ["ping answers with the online text", checkPing],
  // ...
];
```

* The list pairs each name with its check. The names are what you read in the output.
* The loop runs every check, even after one fails. You see every problem in one run.

## Read the exit code

`process.exitCode` is 0 when every check passes, and 1 when one fails. A continuous integration pipeline can use it to stop a build.

## Connection errors

When the host isn't running, `fetch` throws an error. The harness catches it and prints "could not reach the host" for that check, so you can tell a stopped host from a wrong answer.
