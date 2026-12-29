# Errors on Create in Flask

The create route now checks the body before it calculates anything. Each check answers with a clear error, using the same shape as every other error in the contract. Every problem found is listed in `Errors`, so the caller can fix all of them in one go.

This host checks the body by hand, the same way the other hosts do. flask-smorest can validate a body with a schema, but a schema would give its own messages and its own order of checks. Writing the checks out keeps this host matched to the contract.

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

* The first two checks are in `read_body`, which you met in the first step.
* The later checks are in the create route. They run only when the shape is right, so a missing term is reported before a rule is tested on it.

## Check the RequestId

```python
def read_request_id(body: dict, errors: list) -> str | None:
    if "RequestId" not in body:
        return None
    value = body["RequestId"]
    if isinstance(value, str) and value.strip():
        return value
    errors.append("RequestId must be text that isn't blank.")
    return None
```

* If the body has no RequestId, the answer simply leaves it out.
* If it has one, it must be text that is not blank. Otherwise the route adds an error to the list.

## Check that each term is present and a number

```python
def check_terms(body: dict, required: bool) -> list:
    errors = []
    for name in ("Amount", "AnnualRate", "TermMonths"):
        if name not in body:
            if required:
                errors.append(f"{name} is required.")
            continue
        value = body[name]
        if isinstance(value, bool) or not isinstance(value, (int, float)):
            errors.append(f"{name} must be a number.")
        elif name == "TermMonths" and not isinstance(value, int):
            errors.append("TermMonths must be a whole number.")
    return errors
```

* The `for` loop visits each of the three terms in turn.
* `name not in body` checks whether the caller sent the term at all.
* `isinstance(value, bool)` refuses `true` and `false`, because Python counts a bool as a number.
* `isinstance(value, int)` checks that the term count has no decimal part.

## Check the loan rules and answer

```python
@app.post("/loan-quotes")
def create_quote():
    body, error = read_body()
    if error is not None:
        return error
    errors = []
    request_id = read_request_id(body, errors)
    if errors:
        return rejected(400, None, errors)
    errors = check_terms(body, required=True)
    if not errors:
        errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return rejected(400, request_id, errors)
    payment = monthly_payment(body["Amount"], body["AnnualRate"], body["TermMonths"])
    quote = store.add(body["Amount"], body["AnnualRate"], body["TermMonths"], float(payment))
    headers = {"Location": f"/loan-quotes/{quote['Id']}"}
    return Response(json.dumps(envelope(request_id, **view(quote))), status=201, mimetype="application/json", headers=headers)
```

* `validate_terms` comes from the loan library. It checks the limits: the amount is above 0 and at most 10,000,000, the rate is from 0 to 1, and the term is from 1 to 600 months.
* The rule check only runs when the terms are present and are numbers. Otherwise it would test values that are not there.
* Every problem is sent back with status 400, along with the RequestId when the caller sent one.

## Try it

You can see these answers in the Swagger page, which the next lesson adds. Until then, the tests cover each case.

You can start the host in either of two ways:

* Run `python -m ch15_reference_server.app` in a pwsh window in your project folder.
* Click the **Start server** button in the lesson runner.

## Check it automatically

You can run the tests in either of two ways, with the host running:

* Run `python -m pytest tests/test.py` in a second pwsh window in your project folder.
* Click the **Test** button in the lesson runner.
