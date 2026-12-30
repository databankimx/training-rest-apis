# Summary: The Flask Host

Flask gives you a small, clear way to write a host. You add each route with a decorator, you write the checks in one place in the order the contract sets, and flask-smorest writes the description from the blueprints.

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
◉ 415 Unsupported Media Type.
→ Right. The host checks the Content-Type before it reads the body as JSON.
○ 201 Created.
→ 201 is for a successful create, not for a body the host cannot read.
```

```quiz
What does `view` add to a quote before the host sends it?
○ A Location header.
→ The Location header is set on the create route, not in `view`.
○ A new Id.
→ The store makes the Id in `store.add`, not `view`.
○ The RequestId.
→ The RequestId comes from the request, and `envelope` adds it.
◉ TotalPaid.
→ Right. `view` works out TotalPaid from the monthly payment and the term, rounded to the cent.
```

```quiz
Why does flask-smorest need the routes on blueprints?
○ Because Flask cannot run a route on the app.
→ Flask runs routes on the app just as well. The blueprint is for the description.
○ Because blueprints make the checks run faster.
→ The checks run the same on a blueprint. Speed has nothing to do with it.
◉ Because flask-smorest describes only the routes on a blueprint.
→ Right. A route on the plain app would be missing from the description.
○ Because the Location header needs a blueprint.
→ The Location header is set in the create route, whatever the route is registered on.
```

## Next

The next chapter builds the same host in another framework. Its checks, routes, and answers are the same, and only the framework changes.
