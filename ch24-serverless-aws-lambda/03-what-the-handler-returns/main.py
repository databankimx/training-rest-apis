import json


# A handler returns a dictionary. API Gateway reads three keys: statusCode, headers and body.
def handler(event, context):
    answer = {"RequestId": "lesson-1", "Success": True, "Errors": [], "MonthlyPayment": 860.66}
    return {
        "statusCode": 200,
        "headers": {"Content-Type": "application/json"},
        "body": json.dumps(answer),
    }


response = handler({}, None)
print("statusCode:", response["statusCode"])
print("headers:", response["headers"])
print("body:", response["body"])
print("The body is a", type(response["body"]).__name__)
