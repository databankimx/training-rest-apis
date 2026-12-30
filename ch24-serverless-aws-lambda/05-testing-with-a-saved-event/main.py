import json

from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms


# Every answer has the same shape as the calculation action: the request id, whether it worked, the errors, and the payment.
def respond(status, request_id, errors, payment=None):
    answer = {"RequestId": request_id, "Success": status == 200, "Errors": errors}
    if payment is not None:
        answer["MonthlyPayment"] = payment
    return {"statusCode": status, "headers": {"Content-Type": "application/json"}, "body": json.dumps(answer)}


def handler(event, context):
    try:
        body = json.loads(event.get("body") or "{}")
    except json.JSONDecodeError:
        return respond(400, None, ["The body must be JSON."])
    if not isinstance(body, dict):
        return respond(400, None, ["The body must be a JSON object."])

    request_id = body.get("RequestId")
    missing = [name for name in ("Amount", "AnnualRate", "TermMonths") if name not in body]
    if missing:
        return respond(400, request_id, [f"{name} is required." for name in missing])

    errors = validate_terms(body["Amount"], body["AnnualRate"], body["TermMonths"])
    if errors:
        return respond(400, request_id, errors)

    payment = monthly_payment(body["Amount"], body["AnnualRate"], int(body["TermMonths"]))
    return respond(200, request_id, [], payment=float(payment))


# Checks: each line is one behavior of the handler. Each prints PASS or FAIL.
import sys


def check(name, passed):
    print("PASS" if passed else "FAIL", name)
    return passed


saved = {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}
results = [
    check("saved terms answer 200", handler({"body": json.dumps(saved)}, None)["statusCode"] == 200),
    check("the payment is 860.66", abs(json.loads(handler({"body": json.dumps(saved)}, None)["body"])["MonthlyPayment"] - 860.66) < 0.005),
    check("a loan rule answers 400", handler({"body": json.dumps({"Amount": -5, "AnnualRate": 0.06, "TermMonths": 12})}, None)["statusCode"] == 400),
    check("a missing term answers 400", handler({"body": json.dumps({"Amount": 10000, "AnnualRate": 0.06})}, None)["statusCode"] == 400),
    check("text that is not JSON answers 400", handler({"body": "not json"}, None)["statusCode"] == 400),
]
print(f"{sum(results)} of {len(results)} checks passed")
sys.exit(0 if all(results) else 1)
