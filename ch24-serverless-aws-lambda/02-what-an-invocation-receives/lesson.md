# What an Invocation Receives

API Gateway turns an HTTP request into one event, and it passes that event to the function. The event is a dictionary (or, in C#, an `APIGatewayProxyRequest`) with fields that describe the request.

This step reads a saved event, the request a learner would send with `POST /calculate-payment`:

```python
event = {
    "httpMethod": "POST",
    "path": "/calculate-payment",
    "body": json.dumps({"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}),
}
```

* `httpMethod` and `path` are the request line. The function can see which route was called.
* `headers` holds the request headers, such as `Content-Type`.
* `body` holds the request body as a string. It is not a parsed object, so the function must parse it.
* `requestContext` holds information from API Gateway, such as the stage and the request id.

Run the step. The code prints the method, the path, the content type, and the names of the fields in the body. Each line shows a field the handler will read.

The full event is in `samples\events\calculate-payment.json`. The step copies its content into the code, so the runner can run the step without any other file.
