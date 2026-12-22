# What the Function Returns

A function with an HTTP trigger returns a response. The response has three parts: a status code, a content type, and a body. The body is a string, so the answer is converted to JSON text before it is returned.

This step builds the answer for the request in step 02 by hand, so you can see the shape before the function calculates anything.

* The status code is 200, which means the request worked.
* The content type is `application/json`, so the caller knows how to read the body.
* The body is the JSON text of the answer, with the same keys as Chapter 8: `RequestId`, `Success`, `Errors` and `MonthlyPayment`.

Run the step to see the status, the content type, and the body. Python returns a `func.HttpResponse`. JavaScript returns an object with `status`, `headers` and `body`.

The complete files are in the "Complete files" sub-lesson below.
