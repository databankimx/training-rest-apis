# Summary: Azure Functions

## What the chapter built

* The calculation action from The Calculation as an Action as an HTTP-triggered function, in Python and JavaScript.
* A function that reads the request, checks the terms, and returns a response with a status code, a content type and a string body.
* In-process checks that call the function with requests built in code, without Azure or a server.

## What to remember

* A function keeps no state between invocations, so a variable in memory doesn't survive.
* The trigger turns the HTTP request into a request object. The body must be read from that object.
* The response needs a status code and a body, and the content type belongs in the headers.
* An in-process check tests the function's code. It doesn't test the host, the route, the settings or the limits.

## Check yourself

```quiz
Why can't the quote store from Storing Resources in Memory be a variable inside an Azure function?
○ Because a variable is too small to hold a quote.
→ Size is not the problem. Each instance keeps its own copy.
◉ Because a later request may run on a different instance, which doesn't share the first instance's memory.
→ Right. Azure can run each request on a different instance, so a variable would not be shared.
○ Because Azure functions can't store any data at all.
→ Functions can store data in a service. The problem is the memory inside one instance.
○ Because the store needs a server running on port 5000.
→ The store doesn't need a port. The problem is that memory isn't shared.
```

```quiz
What must an HTTP-triggered function return for the caller to get an answer?
○ A string with only the answer, with no status code.
→ The caller needs the status code as well as the answer.
○ A Python dictionary with the body as an object.
→ The body must be a string. An object would not be sent as the response.
○ Nothing, because the platform sends the answer for you.
→ The function must return the response itself.
◉ A response with a status code and a string body.
→ Right. The status code tells the caller what happened, and the body carries the answer.
```

```quiz
What does an in-process check leave out?
◉ The host, the route, the application settings and the platform's limits.
→ Right. Those belong to the deployed function app, so only a deployment can show them.
○ The loan rules, because they run only on the server.
→ The loan rules run inside the function, so the checks test them.
○ The payment calculation, because it is in the shared library.
→ The checks call the library through the function, so they test the payment too.
○ The response body, because it is a string.
→ The checks read the body and compare it, so they test the response.
```
