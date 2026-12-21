# Errors on Create in FastAPI

The create route works for a good body. This step checks the body against a model, so FastAPI's type checks do the first pass, and then maps every problem to the same answers the other hosts give.

The complete files for this step are in the Complete files lesson after this one.

## The body's shape

```python
class LoanRequest(BaseModel):
    RequestId: str
    Amount: StrictInt | StrictFloat
    AnnualRate: StrictInt | StrictFloat
    TermMonths: StrictInt
```

* A `BaseModel` describes the shape of an object. Pydantic checks each field's type when the body is read.
* `StrictInt` and `StrictFloat` refuse a number written as text. Without `Strict`, Pydantic would turn `"10000"` into a number, and the contract says it must be a number already.
* `TermMonths` is a `StrictInt`, so `12.5` fails the type check.

## Read the body

```python
if not is_json(request):
    return rejected(415, None, ["The Content-Type must be application/json."])
try:
    loan = LoanRequest.model_validate_json(raw)
except ValidationError as error:
    return rejected(400, request_id_of(raw), contract_messages(error))
```

* The Content-Type check comes first. A body that isn't JSON gets 415.
* `model_validate_json` reads the text and checks every field. When something is wrong, it raises a `ValidationError` listing each problem.
* `request_id_of` finds the RequestId in a body that is broken, so the error answer can still echo it.

## Map the errors

```python
def contract_messages(error: ValidationError) -> list[str]:
    ...
```

* FastAPI's own answer for a bad body is 422 with its own format. This host turns each problem into the contract's message instead, and the status is 400.
* A missing field gets "is required." A field of the wrong type gets "must be a number." `TermMonths` gets "must be a whole number" when the value is a number that isn't whole.
* `dict.fromkeys` removes repeated messages and keeps their order.

## Check the rules

```python
errors = validate_terms(loan.Amount, loan.AnnualRate, loan.TermMonths)
if errors:
    return rejected(422, loan.RequestId, errors)
```

* A body with the right types can still break a loan rule. `validate_terms` checks those rules, and the answer is 422 Unprocessable Entity.

## Check it

Send POST `/loan-quotes` with the body in the request. You should get 201, as in the last step.

Change `Amount` to `"ten thousand"`. You should get 400 with the message "Amount must be a number."

Change `Amount` to `-1`. You should get 422 with a message from the loan rules.
