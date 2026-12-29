# Homework: The FastAPI Host

Each item is a design question. Write your answer first, then open the spoiler.

## Item 1: Why read the body by hand?

FastAPI can check a body against a model. This host reads the body by hand instead. What does the contract ask for on a bad body, and what would FastAPI answer by default?

~~~spoiler
The contract asks for 400 with its own message. FastAPI's default answer for a bad body is 422 with its own format. Reading the body by hand lets the host give the contract's answer for each problem. A model can still help with the checks, as long as the answers match the contract.
~~~

## Item 2: Why replace the description function?

FastAPI describes every route in the app by default. This host replaces that function with one that keeps only the routes in its table. A developer asks why the table is needed. What would the page show without it, and what do you add when you finish a new route?

~~~spoiler
Without the table, the page would show routes that aren't finished documenting, and it would promise answers the host does not give yet. When you finish a route, add it to the table, then compare its paths and status codes with the answers the host really gives.
~~~

## Item 3: A host on another port

A team starts FastAPI with uvicorn on port 8000, and the lessons assume port 5000. What changes for the harness, and what changes for the page?

~~~spoiler
The harness reads `BASE_URL`, so it can point at port 8000 without a code change. The page takes its address from the ready address and the path in the lesson, so that address must match the host. The contract doesn't name a port, so a client must always be given the address it should call.
~~~
