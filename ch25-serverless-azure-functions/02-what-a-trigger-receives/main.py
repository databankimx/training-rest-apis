import json

import azure.functions as func

# The request object the HTTP trigger receives for one request. The body is built in code, from the same terms as the saved event in the AWS Lambda chapter.
body = json.dumps({"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}).encode("utf-8")
req = func.HttpRequest(
    method="POST",
    url="/api/calculate-payment",
    headers={"Content-Type": "application/json"},
    body=body,
)

print("Method:", req.method)
print("URL:", req.url)
print("Content type:", req.headers["Content-Type"])
print("The body is", type(req.get_body()).__name__)
print("Body fields:", ", ".join(req.get_json()))
