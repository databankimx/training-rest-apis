# Errors on Create in Express

The create route now works for a good body. This step adds the answers for bad ones, so a caller can tell what to fix. Each kind of problem gets its own status code.

The complete files for this step are in the Complete files lesson after this one.

## Read the body

```javascript
function readBody(req, res) {
  if (!isJson(req)) {
    rejected(res, 415, null, ["The Content-Type must be application/json."]);
    return null;
  }
  // ...the JSON parse, the object check and the RequestId check follow.
}
```

* A body that isn't JSON gets 415, Unsupported Media Type. The caller sent a format the host doesn't read.
* `readBody` returns the parsed body, or `null` after it has already sent an error. The route checks for `null` and stops, so it never answers twice.

## Check the terms

```javascript
function checkTerms(body) {
  const errors = [];
  for (const name of ["Amount", "AnnualRate", "TermMonths"]) {
    if (!(name in body)) errors.push(`${name} is required.`);
    else if (typeof body[name] !== "number") errors.push(`${name} must be a number.`);
  }
  return errors;
}
```

* `checkTerms` looks at the shape: each term must be present and must be a number. A missing or wrong-typed term gets 400 Bad Request.
* The function collects every message, so the caller can fix all of them in one try.

## Check the rules

```javascript
errors = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
if (errors.length > 0) return rejected(res, 422, requestId, errors);
```

* `validateTerms` comes from the shared loan library. It checks the rules a loan must follow, such as a positive amount.
* The shape was right but the rule failed, so the answer is 422 Unprocessable Entity.

## Check it

Send POST `/loan-quotes` with the body in the request. You should still get 201, as in the last step.

Change `Amount` to `"ten thousand"`. You should get 400 with the message "Amount must be a number."

Change `Amount` to `-1`. You should get 422 with a message from the loan rules.
