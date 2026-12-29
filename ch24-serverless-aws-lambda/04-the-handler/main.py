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


# Run the handler with the saved event, the same request the calculation action received.
event = {
    "httpMethod": "POST",
    "path": "/calculate-payment",
    "body": json.dumps({"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}),
}
response = handler(event, None)
print(response["statusCode"])
print(response["body"])
