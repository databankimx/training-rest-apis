# Summary: The Minimal API Host

Minimal APIs put each route next to its code. The checks sit in one place in the order the contract sets, and Swashbuckle writes the description from the metadata on each route.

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
Which call sets the Location header on a created quote?
○ `Results.Ok`.
→ `Results.Ok` answers 200 with a body. It doesn't set a Location header.
○ `Answers.QuoteBody`.
→ `QuoteBody` builds the fields of the answer. It doesn't set headers.
◉ `Results.Created`.
→ Right. Its first argument is the address of the new quote, and it becomes the Location header.
○ `MapPost`.
→ `MapPost` ties the route to its code. The header comes from `Results.Created`.
```

```quiz
What does `Produces` change?
○ What the route returns.
→ `Produces` doesn't change the answer. The route still returns what it always did.
○ The status code the host sends.
→ The status code comes from the route. `Produces` only describes it.
○ Which address the host listens on.
→ The address comes from `UseUrls`.
◉ What the Swagger page shows for each route.
→ Right. `Produces` describes an answer, and Swashbuckle writes it into the description.
```

## Next

The next chapter builds the same host in another framework. Its checks, routes, and answers are the same, and only the framework changes.
