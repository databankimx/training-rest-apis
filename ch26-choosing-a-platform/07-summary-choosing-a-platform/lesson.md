# Summary: Choosing a Platform

## What the chapter compared

* Seven hosts in one table: ASP.NET Core MVC, ASP.NET Core Minimal API, FastAPI, Flask, Express, AWS Lambda behind API Gateway, and Azure Functions with HTTP triggers.
* The differences in routing, reading the body, validation, error shape, description, state, and hosting.

## What to remember

* A difference in the table is a fact about the host. It is not a fact about the API.
* Each host fits a team under certain conditions. The team's skills, its hosting rules, and its need for state decide between the hosts.
* A host that keeps no state between calls, such as a function, needs a separate service for any data that lasts.
* The URLs, methods, status codes, body shapes, and rules stay the same when the host changes.

## Check yourself

```quiz
Why does a service that keeps quotes in memory not fit a function host?
○ Because a function can't return JSON.
→ A function can return JSON. The problem is the state.
◉ Because a function keeps no state between calls, so the quotes would be lost or split across copies.
→ Right. The state would need a separate service, which the function would then depend on.
○ Because a function can't have a route.
→ A function has a route. The problem is that memory doesn't last between calls.
○ Because functions can't be written in C#.
→ Functions can be written in C#. The problem is the state.
```

```quiz
What does a team keep the same when it changes hosts?
◉ The URLs, methods, status codes, and body shapes.
→ Right. Those belong to the contract, and the contract stays the same on every host.
○ The language and the framework.
→ The language and the framework change with the host.
○ The description page, because each host builds its own.
→ Each host builds its own page, so the page changes.
○ The server the API runs on.
→ The server changes with the host, for example a function has no server the team runs.
```

```quiz
Which host gives a team a description and a page with the least extra work?
○ AWS Lambda behind API Gateway.
→ Lambda publishes an OpenAPI file, but it has no page of its own.
○ Azure Functions with HTTP triggers.
→ The team writes its own description for Azure Functions.
○ Express.
→ Express needs the team to set up its description.
◉ FastAPI.
→ Right. FastAPI builds its description and docs page in.
```
