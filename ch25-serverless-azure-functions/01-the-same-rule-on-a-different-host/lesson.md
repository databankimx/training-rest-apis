# The Same Rule on a Different Host

The AWS Lambda chapter put the calculation action behind API Gateway and a Lambda function. Azure has the same idea under a different name. This step puts the two side by side, so the parts you learned in the AWS Lambda chapter have a matching part in Azure.

The table compares the same design terms in both platforms.

| Design term | AWS Lambda behind API Gateway | Azure Functions with an HTTP trigger |
|---|---|---|
| The front door | API Gateway turns the HTTP request into an event | The HTTP trigger turns the HTTP request into a request object |
| The unit of work | One invocation of the function for each request | One invocation of the function for each request |
| The input | A saved event, with the body as a string | A request object, with the body as bytes or a string |
| The output | An object with `statusCode`, `headers` and a string `body` | A response object with a status code, headers and a body |
| The route | Set in API Gateway | Set in the function with `route` |
| The state | None between invocations | None between invocations |
| The packaging | The function's own package, with the library copied in | The function app's own project, with the library copied in |

The rule is the same on both platforms. The function receives one request, checks it, calculates the payment, and returns one answer. It keeps nothing between requests.

The differences are in the details:

* Azure groups functions into a function app, with one set of host settings for all of them.
* Azure's HTTP trigger is declared in the code. In the AWS Lambda chapter, the route lived in API Gateway.
* Azure's request and response objects come from the platform's own libraries, so the samples in this chapter build them in code.

The samples in this chapter use C#, Python and JavaScript.

No Azure account is needed for the steps. Each sample builds its request in code, calls the function directly, and prints the response.
