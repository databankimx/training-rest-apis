# What the Handler Returns

A handler returns a response that API Gateway can send back to the caller. It has three parts:

```python
return {
    "statusCode": 200,
    "headers": {"Content-Type": "application/json"},
    "body": json.dumps(answer),
}
```

* `statusCode` is the HTTP status, such as 200 for success or 400 for terms that break a loan rule.
* `headers` sets the response headers, such as the content type.
* `body` is the response body as a string. API Gateway doesn't convert an object for you, so `json.dumps` (or `JSON.stringify` in JavaScript) makes the string.

## Try it

Choose Python in the lesson runner, then click **Run**. You should see three lines that start with `statusCode`, `headers`, and `body`, followed by the line `The body is a str`. The body line holds the answer as text, with the payment of 860.66.

If you prefer a terminal, open PowerShell 7 in this step's folder and run:

```pwsh
$env:PYTHONPATH = "..\..\samples\python"
python main.py
```

## Check it automatically

This step has no automatic check. Its job is to show the shape of the response, which the step named Testing with a Saved Event checks.
