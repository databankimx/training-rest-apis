import json

import azure.functions as func

from loancalculator.payment import monthly_payment
from loancalculator.validation import validate_terms

app = func.FunctionApp(http_auth_level=func.AuthLevel.ANONYMOUS)


# Every answer has the same shape as the calculation action: the request id, whether it worked, the errors, and the payment.
def respond(status, request_id, errors, payment=None):
    answer = {"RequestId": request_id, "Success": status == 200, "Errors": errors}
    if payment is not None:
        answer["MonthlyPayment"] = payment
    return func.HttpResponse(json.dumps(answer), status_code=status, mimetype="application/json")


@app.route(route="calculate-payment", methods=["POST"])
def calculate_payment(req: func.HttpRequest) -> func.HttpResponse:
    try:
        body = req.get_json()
    except ValueError:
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


# Five checks. Each builds a request in code, calls the function, and compares the result.
def build(body_bytes):
    return func.HttpRequest(method="POST", url="/api/calculate-payment", headers={"Content-Type": "application/json"}, body=body_bytes)

def check(name, ok):
    print(("PASS" if ok else "FAIL"), name)
    return ok

results = []
good = calculate_payment(build(json.dumps({"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}).encode()))
results.append(check("valid request returns 200", good.status_code == 200))
results.append(check("valid request has the monthly payment", abs(json.loads(good.get_body())["MonthlyPayment"] - 860.66) < 0.005))
results.append(check("RequestId is echoed", json.loads(good.get_body())["RequestId"] == "lesson-1"))
bad = calculate_payment(build(json.dumps({"RequestId": "lesson-2", "Amount": -5, "AnnualRate": 0.06, "TermMonths": 12}).encode()))
results.append(check("negative amount returns 400", bad.status_code == 400))
notjson = calculate_payment(build(b"not json"))
results.append(check("non-JSON body returns 400", notjson.status_code == 400))
print(f"{sum(results)} of {len(results)} checks passed")
