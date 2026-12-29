# What the Handler Returns

A handler returns a response that API Gateway can send back to the caller. It has three parts:

```python
return {
    "statusCode": 200,
    "headers": {"Content-Type": "application/json"},
    "body": json.dumps(answer),
}
```

* `statusCode` is the HTTP status, such as 200 for success or 422 for terms that break a loan rule.
* `headers` sets the response headers, such as the content type.
* `body` is the response body as a string. API Gateway doesn't convert an object for you, so `json.dumps` (or `JSON.stringify` in JavaScript) makes the string.

Run the step. The code builds a response, prints it, and shows that the body is a string, not an object.

* A handler that returns the answer without a status code gives the caller an error from API Gateway.
* The shape of the answer matches the Chapter 8 action, so a caller that knows the action can read it without changes.
