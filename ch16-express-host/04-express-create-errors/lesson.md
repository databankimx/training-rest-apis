# Errors on Create in Express

The create route now checks the body before it calculates anything. Each check answers with a clear error, using the same shape as every other error in the contract. Every problem found is listed in `Errors`, so the caller can fix all of them in one go.

The complete files for this step are in the Complete files lesson after this one.

## The order of the checks

The checks run in the same order the contract sets. Each check either stops the request with an error or lets it go on to the next check.

```mermaid
flowchart TD
  A[Request arrives] --> B{Content-Type is JSON?}
  B -- No --> E1[415 Unsupported Media Type]
  B -- Yes --> C{Body is valid JSON object?}
  C -- No --> E2[400 Bad Request]
  C -- Yes --> D{RequestId is blank or wrong type?}
  D -- Yes --> E2
  D -- No --> F{Each term present and a number?}
  F -- No --> E2
  F -- Yes --> G{Loan rules hold?}
  G -- No --> E2
  G -- Yes --> H[Calculate, store, 201 Created]
```

* The first two checks are in `readBody`, which you met in the first step.
* The later checks are in the create route. They run only when the shape is right, so a missing term is reported before a rule is tested on it.

## Check the RequestId

```javascript
function readRequestId(body, errors) {
  if (!("RequestId" in body)) return null;
  const value = body.RequestId;
  if (typeof value === "string" && value.trim() !== "") return value;
  errors.push("RequestId must be text that isn't blank.");
  return null;
}
```

* If the body has no RequestId, the answer simply leaves it out.
* If it has one, it must be text that is not blank. Otherwise the route adds an error to the list.

## Check that each term is present and a number

```javascript
function checkTermsPresent(body) {
  const errors = [];
  for (const name of ["Amount", "AnnualRate", "TermMonths"]) {
    const value = body[name];
    if (!(name in body)) errors.push(`${name} is required.`);
    else if (typeof value !== "number") errors.push(`${name} must be a number.`);
    else if (name === "TermMonths" && !Number.isInteger(value)) errors.push("TermMonths must be a whole number.");
  }
  return errors;
}
```

* The `for` loop visits each of the three terms in turn.
* `name in body` checks whether the caller sent the term at all.
* `typeof value !== "number"` catches a term sent as text, such as `"10000"`.
* `Number.isInteger` checks that the term count has no decimal part.

## Check the loan rules

```javascript
let problems = checkTermsPresent(body);
if (problems.length === 0) problems = validateTerms(body.Amount, body.AnnualRate, body.TermMonths);
if (problems.length > 0) return rejected(res, 400, requestId, problems);
```

* `validateTerms` comes from the loan library. It checks the limits: the amount is above 0 and at most 10,000,000, the rate is from 0 to 1, and the term is from 1 to 600 months.
* The rule check only runs when the terms are present and are numbers. Otherwise it would test values that are not there.
* Every problem is sent back with status 400, along with the RequestId when the caller sent one.

## Try it

You can start the host in either of two ways:

* Run `node server.js` in a pwsh window in your project folder.
* Click the **Start server** button in the lesson runner.

Then try these bodies with a tool such as the Swagger page or a small script:

* A body sent as plain text, with the Content-Type set to text/plain. It should get 415.
* A body with `"TermMonths": 1.5`. It should get 400 and the message "TermMonths must be a whole number."
* A body with `"Amount": 0`, `"AnnualRate": 2`, and `"TermMonths": 1000`. It should get 400 with three messages, one for each rule.

## Check it automatically

You can run the tests in either of two ways, with the host running:

* Run `node --test tests/test.js` in a second pwsh window in your project folder.
* Click the **Test** button in the lesson runner.
