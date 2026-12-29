import json

import azure.functions as func


# An HTTP trigger returns an HttpResponse. Its body is a string or bytes, and its status code is set by the function.
def calculate_payment_answer() -> func.HttpResponse:
    answer = {"RequestId": "lesson-1", "Success": True, "Errors": [], "MonthlyPayment": 860.66}
    return func.HttpResponse(json.dumps(answer), status_code=200, mimetype="application/json")


response = calculate_payment_answer()
print("Status:", response.status_code)
print("Content type:", response.mimetype)
print("Body:", response.get_body().decode("utf-8"))
