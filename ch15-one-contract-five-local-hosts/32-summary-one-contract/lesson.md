# Summary: One Contract, Five Local Hosts

## What stayed the same

* Every host has the same routes, the same JSON bodies, and the same status codes.
* Every host answers with the same response shape: `RequestId`, `Success`, and `Errors`, with the collection under its named key.
* Every host passes the same requests: Ping, Test, read one, create, and the validation cases.

## What each host did differently

* Routing, validation, and error handling are written in each host's own way, such as Express middleware, FastAPI models, Flask blueprints, and controller attributes.
* The description comes from a different source on each host. Express uses a hand-written `openapi.yaml`. FastAPI generates its own. Flask uses flask-smorest, and it describes only the routes on blueprints. MVC and Minimal API use Swashbuckle.
* Each host reads `PORT` and `HOST` at deployment, and each one listens on `http://localhost:5000` by default.

## The rules to remember

* Test every host with the same requests, so a difference between hosts shows up as a failure.
* A description is a promise, so it must match what the host really answers.
* Put the route a learner must see in the place the framework expects, such as a blueprint in Flask.
* The contract is the reference. When a host disagrees with it, fix the host.

## Check yourself

```quiz
Why does the Flask description cover only some of the routes?
○ Flask does not support OpenAPI descriptions.
→ Flask does support them, through flask-smorest.
◉ flask-smorest describes only the routes on a blueprint, so the loan routes live on one.
→ Right. A route outside a blueprint is not in the description.
○ The Swagger page hides routes that have no examples.
→ The page shows what the description contains. The gap is in the description.
○ The description is generated from the README.
→ The description comes from the routes and their declarations.
```

```quiz
What do the PORT and HOST environment variables do at deployment?
○ They set the version of the API in the description.
→ The version is set in the code, not by these variables.
○ They change the response shape for each host.
→ The response shape stays the same on every host.
○ They turn on the Swagger page.
→ The Swagger page is part of each host's code.
◉ They choose the address the host listens on, with localhost and port 5000 as the defaults.
→ Right. A real server sets them. The lessons use the defaults.
```

```quiz
Which part of the contract must match exactly across all five hosts?
◉ The routes, the JSON bodies, and the status codes.
→ Right. A client written for one host must work with every other host.
○ The names of the source files and folders.
→ Each host may organize its files its own way.
○ The text of the error messages, word for word.
→ The messages must mean the same thing, but the wording is the host's choice.
○ The order in which the hosts start.
→ Start order does not affect the contract.
```
