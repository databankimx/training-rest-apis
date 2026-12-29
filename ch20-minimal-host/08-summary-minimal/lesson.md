# Summary: The ASP.NET Core Minimal API Host

## What you built

* A host with one `MapGet` or `MapPost` call for each route, answering Ping, Test, reading one quote, creating a quote, and the validation cases.
* A description from Swashbuckle, where each unfinished route is hidden with a call on that route.
* A deployment step that reads the port from the environment and runs the app on the server.

## The rules to remember

* Minimal APIs have no controller attributes to filter, so each route carries its own setting.
* JSON names stay as the contract writes them, because the host sets the naming for its responses.
* A create answers 201 and sends the Location header of the new quote.

## Check yourself

```quiz
Why does a Minimal API route need its own call to control the description?
○ Minimal APIs cannot be described at all.
→ They can. Swashbuckle describes them.
○ Minimal APIs answer every route with the same status code.
→ Each route answers with its own status code.
○ The description reads the route names from the Swagger page.
→ The description comes from the code of each route.
◉ Minimal APIs have no controller attributes to filter, so each route carries its own setting.
→ Right. Each route decides for itself whether the page shows it.
```

```quiz
What does `ConfigureHttpJsonOptions` keep in the JSON?
○ Every property in lowercase.
→ That is the opposite of what this line does.
◉ The property names as they are written in C#, such as `RequestId`.
→ Right. The contract's names stay as they are.
○ The example bodies for the Swagger page.
→ The examples come from the route metadata, not from this setting.
○ The port the host listens on.
→ The port comes from the environment at deployment.
```

```quiz
What does `Results.Created` send for a new quote?
◉ A 201 status, and a Location header with the address of the new quote.
→ Right. The contract asks for both.
○ A 200 status with no body.
→ A create answers 201, not 200.
○ A 302 redirect to the Swagger page.
→ A redirect is not the answer to a create.
○ A 204 status with the quote left out.
→ The quote is part of the answer.
```
