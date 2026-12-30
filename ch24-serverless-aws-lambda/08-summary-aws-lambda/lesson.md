# Summary: AWS Lambda

## What the chapter built

* The calculation action from The Calculation as an Action as a handler, in C#, Python and JavaScript.
* A handler that reads the saved API Gateway event, checks the terms, and returns a response with a status code, headers and a string body.
* Saved-event checks that run the handler without AWS, an account, or a server.

## What to remember

* A function keeps no state between invocations, so a store in memory doesn't survive.
* The request reaches the handler as an event, and the body is a string that the handler must parse.
* The response needs a status code, headers and a string body.
* A saved-event check tests the handler's code. It doesn't test API Gateway, the role, or the timeout.

## Check yourself

```quiz
Why can't the quote store from Storing Resources in Memory be a dictionary inside a Lambda function?
○ Because a dictionary is too small to hold a quote.
→ Size is not the problem. The copies don't share memory.
○ Because Lambda functions can't store any data.
→ Functions can store data in a service. The problem is the memory inside one copy.
◉ Because a later request may run in a different copy of the function, which doesn't share the first copy's memory.
→ Right. Each invocation can run in its own copy, so the dictionary would not be shared.
○ Because the store would need a server running on port 5000.
→ The store doesn't need a port. The problem is that memory isn't shared.
```

```quiz
What must a handler return for API Gateway to send a response?
◉ An object with statusCode, headers, and a body that is a string.
→ Right. API Gateway reads those three keys to build the HTTP response.
○ A string with only the answer, with no status code.
→ API Gateway needs the status code and headers, not just the answer.
○ A Python dictionary with the body as an object.
→ The body must be a string. An object would fail in API Gateway.
○ Nothing, because the platform sends the answer for you.
→ The handler must return the response itself.
```

```quiz
What does a saved-event check leave out?
○ The loan rules, because they run only in the server.
→ The loan rules run in the handler, so the checks test them.
◉ How API Gateway parses the request, and the function's role and timeout.
→ Right. Those belong to AWS, so only a deployed test can show them.
○ The payment calculation, because it is in the shared library.
→ The checks call the library through the handler, so they test the payment too.
○ The response body, because it is a string.
→ The checks read and compare the response body.
```
