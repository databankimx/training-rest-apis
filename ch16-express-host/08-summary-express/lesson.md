# Summary: The Express Host

## What you built

* A host that answers Ping, Test, reading one quote, creating a quote, and the validation cases.
* A description written by hand in `openapi.yaml`, served at `/openapi.json` and shown on a Swagger UI page at `/docs`.
* A deployment step that reads `PORT` and `HOST`, and that runs in production mode when `NODE_ENV` says so.

## The rules to remember

* A description written by hand is a promise, so it has to match the routes the host really answers.
* Keep every answer the contract requires, including the ones the framework would not give by default.
* Test the host with the same requests the other hosts get, so a difference shows up as a failure.

## Check yourself

```quiz
Why does the Express description need checking after every change?
○ Express rewrites the file every time the host starts.
→ Express serves the file as written. It doesn't rewrite it.
○ The Swagger page cannot show a route that has a body.
→ It can. The file has to describe the route.
◉ Nothing generates the file, so it is only as complete as the person who wrote it.
→ Right. A route missing from the file is missing from the page.
○ The file must match the code of the other hosts.
→ It must match this host's routes. Each host has its own description.
```

```quiz
What does production mode change in Express?
○ The routes the host answers.
→ The routes stay the same in both modes.
◉ It turns off the detailed error messages.
→ Right. Set `NODE_ENV` on the real server.
○ The JSON bodies the host returns.
→ The bodies stay the same in both modes.
○ The port the host listens on.
→ The port comes from `PORT`, not from this setting.
```

```quiz
Which part of the contract must match exactly on every host?
○ The order of the functions in the code.
→ The layout of the code is the host's own choice.
○ The name of the file that holds the description.
→ File names are not part of the contract.
○ The text of every error message, word for word.
→ The messages must mean the same thing, but the wording can differ.
◉ The routes, the JSON bodies, and the status codes.
→ Right. A client written for one host must work with every other host.
```
