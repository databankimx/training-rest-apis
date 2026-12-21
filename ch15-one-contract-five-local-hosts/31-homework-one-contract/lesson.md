# Homework: One Contract, Five Local Hosts

Each item is a design question. Write your answer first, then open the spoiler.

## Item 1: What may a host do differently?

Express validates with middleware, MVC validates with attributes, and FastAPI validates with models. A team asks which of these differences are fine to keep and which must match the contract. Give one example of each kind.

~~~spoiler
The way a host routes, validates, and handles errors may differ, because those are the framework's own tools. The response shape, the routes, the bodies, and the status codes must match the contract, or a client written for one host fails on another.
~~~

## Item 2: A flask description with a gap

A team checks the Flask description and finds the loan routes but not a helper route it added outside the blueprint. Why does the description leave that route out, and what would you check before you trust the description?

~~~spoiler
flask-smorest describes only the routes on a blueprint, so a route outside one never appears. Before trusting the description, compare its paths with the routes the host really serves, and make sure every route a client needs sits on the blueprint.
~~~

## Item 3: A host on another port

A team sets PORT to 8000 when it deploys FastAPI. The lessons' harness and page both assume port 5000. What changes for the harness, and what changes for the page?

~~~spoiler
The harness reads BASE_URL, so it can point at port 8000 without a code change. The page gets the address from the host's ready address and its path, so the lesson's ready address needs to match the host. The contract does not name a port, so a client must always be given the address it should call.
~~~
