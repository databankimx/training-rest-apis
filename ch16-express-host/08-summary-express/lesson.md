# Summary: The Express Host

Express gives you a small, clear way to write a host. You name each route, and you write the checks yourself, in one place, in the same order the contract sets.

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
◉ 415 Unsupported Media Type.
→ Right. The host checks the Content-Type before it reads the body as JSON.
○ 404 Not Found.
→ 404 means no quote has the Id in the address. It has nothing to do with the Content-Type.
○ 201 Created.
→ 201 is for a successful create, not for a body the host cannot read.
```

```quiz
What does `view` add to a quote before the host sends it?
○ A Location header.
→ The Location header is set on the create route, not in `view`.
○ A new Id.
→ The store makes the Id in `addQuote`, not `view`.
○ The RequestId.
→ The RequestId comes from the request, and `answer` adds it.
◉ TotalPaid.
→ Right. `view` works out TotalPaid from the monthly payment and the term, rounded to the cent.
```

```quiz
Where does the Swagger page get its description?
○ From the stock sample in the Swagger library.
→ That sample is the one the host must stop from answering first, so it never shows this API.
○ From a database.
→ This host keeps no database. It reads the description from a file.
◉ From `openapi.yaml`, read when the host starts.
→ Right. The host parses the file once and serves it at `/openapi.json` and on the Swagger page.
○ From the Location header.
→ The Location header is part of a create answer. It has nothing to do with the description.
```

## Next

The next chapter builds the same host in another framework. Its checks, routes, and answers are the same, and only the framework changes.
