# Summary: The FastAPI Host

## What you built

* A host that answers Ping, Test, reading one quote, creating a quote, and the validation cases.
* A description that FastAPI builds from its routes, limited by a table to the routes that are finished, and shown on a Swagger UI page at `/docs`.
* A deployment step that runs the app with uvicorn and reads the port from the environment.

## The rules to remember

* A bad body gets the contract's answer, which is 400 here, not FastAPI's default 422.
* The description shows only the routes in the table, so add a route to the table only when it is finished.
* Turning off `redirect_slashes` gives a plain 404 for an address with a slash at the end, as the contract asks.

## Check yourself

```quiz
Why does this host turn off `redirect_slashes`?
◉ So an address with a slash at the end gets a plain 404, as the contract asks.
→ Right. Without the setting, FastAPI would send the caller to the address without the slash.
○ So the Swagger page can be served at `/docs/`.
→ The page's extra addresses are handled separately. The setting is about routes.
○ So a body can arrive without a Content-Type header.
→ The Content-Type check is written by hand. This setting does not change it.
○ So the port can be 8000 on a real server.
→ The port is chosen when the server starts, not by this setting.
```

```quiz
Why does a bad body get 400 instead of FastAPI's 422?
○ The contract has no status code for a bad body.
→ It does. The contract uses 400.
○ FastAPI cannot send a 422.
→ FastAPI sends 422 by default. This host chooses a different answer.
◉ The contract asks for 400 with its own message, and the host maps each problem to it.
→ Right. The host turns every problem into the contract's answer.
○ 422 is only for create routes.
→ This host uses 400 for every bad body, on every route that reads one.
```

```quiz
Why does the FastAPI description use a table of routes?
○ FastAPI cannot describe a route that has no example.
→ FastAPI can describe such a route. The table is about what is finished.
◉ So the page doesn't show routes that you haven't finished documenting.
→ Right. The table keeps unfinished routes off the page.
○ So the description is smaller on the server.
→ Size is not the reason. The table decides which routes the page shows.
○ So the description can be served without uvicorn.
→ The table has nothing to do with uvicorn.
```
