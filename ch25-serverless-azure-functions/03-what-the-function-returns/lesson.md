# What the Function Returns

A function with an HTTP trigger returns a response. The response has three parts: a status code, a content type, and a body. The body is a string, so the answer is converted to JSON text before it is returned.

This step builds the answer for the request in What a Trigger Receives by hand, so you can see the shape before the function calculates anything.

* The status code is 200, which means the request worked.
* The content type is `application/json`, so the caller knows how to read the body.
* The body is the JSON text of the answer, with the same keys as the calculation action: `RequestId`, `Success`, `Errors` and `MonthlyPayment`.

Run the step to see the status, the content type, and the body. Python returns a `func.HttpResponse`. JavaScript returns an object with `status`, `headers` and `body`.

## Try it

Choose Python in the lesson runner, then click **Run**. You should see the status `200`, the content type `application/json`, and the body with the payment of 860.66.

If you prefer a terminal, open PowerShell 7 in this step's folder and run:

```pwsh
python main.py
```

## Check it automatically

This step has no automatic check. The step named Testing with a Built Request checks the answer.

The complete files are on the Complete files page at the end of this step.
