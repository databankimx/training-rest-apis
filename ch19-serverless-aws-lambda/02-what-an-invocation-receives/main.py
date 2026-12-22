import json

# The saved API Gateway event for one request. The same content is in samples/events/calculate-payment.json.
event = {
    "resource": "/calculate-payment",
    "path": "/calculate-payment",
    "httpMethod": "POST",
    "headers": {"Accept": "application/json", "Content-Type": "application/json"},
    "queryStringParameters": None,
    "pathParameters": None,
    "requestContext": {"httpMethod": "POST", "stage": "prod", "requestId": "c6af9ac6-7b61-11e6-9a41-93e8deadbeef"},
    "body": json.dumps({"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}),
    "isBase64Encoded": False,
}

print("Method:", event["httpMethod"])
print("Path:", event["path"])
print("Content type:", event["headers"]["Content-Type"])
print("The body is a", type(event["body"]).__name__)

body = json.loads(event["body"])
print("Body fields:", ", ".join(body))
