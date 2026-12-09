import json

body = '{"RequestId":"123ABC","Amount":10000,'
try:
    json.loads(body)
except json.JSONDecodeError as error:
    print("400 Bad Request:", error.msg)
