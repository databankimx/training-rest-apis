# Summary: The ASP.NET Core MVC Host

ASP.NET Core MVC gives you controllers. Each route is an attribute on a method, the checks sit in one place in the order the contract sets, and Swashbuckle writes the description from the attributes.

## What the host does

* It answers Ping and Test, reads one quote, and creates a quote with 201 Created and a Location header.
* It checks the Content-Type and the JSON before it looks at the values.
* It sends every error in one shape, with every problem listed in `Errors`.
* It serves the description at `/openapi.json` and the Swagger page at `/docs`.
* It reads its address from PORT and HOST, so the same code runs on a server.

## Check your understanding

```quiz
Which status does the host send when a create request has no JSON Content-Type?
○ 400 Bad Request.
→ 400 is for a body that is JSON but has a wrong or missing value, or that is not valid JSON.
○ 404 Not Found.
→ 404 means no quote has the Id in the address. It has nothing to do with the Content-Type.
○ 201 Created.
→ 201 is for a successful create, not for a body the host cannot read.
◉ 415 Unsupported Media Type.
→ Right. The host checks the Content-Type before it reads the body as JSON.
```

```quiz
Why does the create route read the body by hand instead of letting MVC bind it?
◉ Because MVC's own messages and order would differ from the contract.
→ Right. Reading the body by hand keeps the messages and the order the contract sets.
○ Because MVC cannot read a JSON body.
→ MVC reads JSON bodies well. The reason is that the contract sets the messages and the order.
○ Because the store needs the raw body.
→ The store takes the terms, not the raw body.
○ Because the Location header needs the body.
→ The Location header comes from the new quote's Id, not from the body.
```

```quiz
What does a `ProducesResponseType` attribute change?
○ What the action returns.
→ The attribute doesn't change the answer. The action still returns what it always did.
○ The status code the host sends.
→ The status code comes from the action. The attribute only describes it.
○ Which routes the host listens on.
→ Routes come from the route attributes, such as `HttpGet`.
◉ What the Swagger page shows for each route.
→ Right. The attribute describes an answer, and Swashbuckle writes it into the description.
```

## Next

The next chapter builds the same host in another framework. Its checks, routes, and answers are the same, and only the framework changes.
