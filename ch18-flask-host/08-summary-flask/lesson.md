# Summary: The Flask Host

## What you built

* A host that answers Ping, Test, reading one quote, creating a quote, and the validation cases, with each check written by hand.
* A description from flask-smorest, built from the routes on a blueprint and shown on a Swagger UI page at `/docs`.
* A deployment step that runs the app through a WSGI server and reads the port from the environment.

## The rules to remember

* flask-smorest describes only the routes on a blueprint, so the loan routes must live on one.
* Keep the checks visible, so every answer the contract requires is easy to find.
* Debug mode stays off on a real server, and the built-in server is for development only.

## Check yourself

```quiz
Why do the loan quote routes live on a blueprint?
○ Blueprints make Flask faster.
→ Speed is not the reason.
○ The Ping and Test routes must also live on one.
→ Those two routes stay on the app, so they don't appear in the description.
○ Blueprints hide the routes from a browser.
→ A blueprint groups routes. It doesn't hide them.
◉ flask-smorest describes only the routes on a blueprint, so the loan routes need one.
→ Right. A route outside a blueprint is not in the description.
```

```quiz
What is Flask's built-in server for?
◉ Development. It isn't meant to face the internet, and a real server runs the app through a WSGI server.
→ Right. Use a WSGI server for production.
○ Production, with debug mode turned on.
→ Debug mode stays off on a real server.
○ Serving the Swagger page only.
→ The built-in server runs the whole app in development.
○ Reading the quote store.
→ The store is part of the app, not the server.
```

```quiz
Why does the Flask host check bodies by hand?
○ Flask cannot read JSON.
→ Flask reads JSON. The host's choice is about the checks.
○ The contract forbids validation libraries.
→ The contract doesn't say how the checks are written.
◉ So each check and its message stays visible and matches the contract.
→ Right. Every answer the contract requires is easy to find.
○ Flask reads only form data.
→ Flask reads JSON bodies too.
```
