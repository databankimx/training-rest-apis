# Summary: The Shared Contract

## What the contract fixes

* The five routes: Ping, Test, Test with a `RequestId` in the address, read one quote, and create a quote.
* The quote and its fields, the limits on the loan terms, and the fields the server sets.
* The response envelope: `RequestId`, `Success`, and an `Errors` array that is never `null`.
* The status codes, and the answer each one means.
* The order of the checks, and the messages they add to `Errors`.

## What each host decides

* How routes, validation, and errors are written in its framework.
* How its description is built, and how its Swagger page is served.
* How its port and address are set at deployment.
* How its files are arranged.

## Where to go next

Learning more than one host is worthwhile. Each framework shows a different way to route, validate, and describe the same contract, and comparing them makes the contract's rules easier to see. You don't have to do them all in order, though. You can go straight to the host chapter that matches your design:

* The Express Host: a JavaScript host, where each route is one line.
* The FastAPI Host: a Python host that builds its description from routes and models.
* The Flask Host: a Python host with checks written by hand and a description from flask-smorest.
* The ASP.NET Core MVC Host: a controller-based C# host, with a Swashbuckle description.
* The ASP.NET Core Minimal API Host: a C# host where each route is one call.

Each host chapter needs only this chapter before it, so start with the one that matches the stack your team uses.

## Check yourself

```quiz
Which part of a host does the contract fix?
○ The framework that routes the requests.
→ The framework is the host's choice. The contract doesn't name one.
◉ The routes, the field names, and the status codes.
→ Right. A client depends on these, so every host must match them.
○ The layout of the project folders.
→ The folder layout is the host's own choice.
○ The tool that builds the description.
→ The tool is the host's choice, as long as the description matches the routes.
```

```quiz
What does `Errors` contain when a request succeeds?
○ null
→ Errors is never null. A caller can loop over it without a check.
○ The string "none".
→ Errors is an array of strings, so it never holds a single string.
◉ An empty array.
→ Right. Errors is always an array, and it is empty when Success is true.
○ It is missing from the answer.
→ Errors is always present in a JSON answer.
```

```quiz
Which status code does a successful create return?
○ 200 OK.
→ 200 is for a read, a Ping, or a Test. A create makes something new.
○ 204 No Content.
→ 204 has no body, and a create answers with the new quote.
◉ 201 Created, with a Location header that names the new quote.
→ Right. The Location header tells the caller where the quote lives.
○ 400 Bad Request.
→ 400 is for a bad request, not for a successful create.
```
