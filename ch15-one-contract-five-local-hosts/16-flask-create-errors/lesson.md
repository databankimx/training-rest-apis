# Errors on Create in Flask

The create route works for a good body. This step checks the body, and it does the checks by hand, the same way the Express host does. Each check adds its message, and each message is the contract's message.

The complete files for this step are in the Complete files lesson after this one.

## Why by hand

Flask doesn't check the shape of a body by itself. You can add a validation library, and flask-smorest uses marshmallow for it, but this step keeps the checks visible so you can see every answer the contract requires. Later steps show how flask-smorest changes this.

## Read the body

```python
def read_body():
    if not is_json():
        return None, rejected(415, None, ["The Content-Type must be application/json."])
    ...
```

* `read_body` returns two values: the body, or the error answer. The route checks the second value and returns the error when it's there.
* The Content-Type check gives 415 for a body that isn't JSON.
* A body that doesn't parse gets 400. So does a body that parses but isn't an object, and a body with no RequestId.

## Check the terms

```python
def check_terms(body: dict) -> list:
    ...
```

* Each term is checked in turn. A missing term adds "is required." A term that isn't a number adds "must be a number."
* `TermMonths` also has to be a whole number. The check adds "must be a whole number" when it's a number with a fraction.
* Every check adds to the same list, so a body with two problems gets both messages.

## Check the loan rules

```python
errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
if errors:
    return rejected(422, request_id, errors)
```

* A body with the right types can still break a loan rule. `validate_terms` checks those rules, and the answer is 422 Unprocessable Entity.
* The 422 answer keeps the RequestId, so the caller can match the answer to its request.

## Check it

Send POST `/loan-quotes` with the body from the last step. You should get 201, as before.

Change `Amount` to `"ten thousand"`. You should get 400 with the message "Amount must be a number."

Change `Amount` to `-1`. You should get 422 with a message from the loan rules.
