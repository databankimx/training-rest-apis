# Homework: The Express Host

Each item is a design question. Write your answer first, then open the spoiler.

## Item 1: Which parts of Express may differ?

The Express host reads each body as text and checks it in code inside the route. A team asks which parts of this host are free to differ from the other hosts, and which must match the contract. Give one example of each.

~~~spoiler
How a route is written, how the body is read, and how the checks are arranged are the host's own choices. The routes, the JSON bodies, the status codes, and the response shape must match the contract, or a client written for another host fails on this one.
~~~

## Item 2: A description written by hand

The Express description lives in `openapi.yaml`, and nothing generates it. A new route goes live, but nobody updates the file. What does the Swagger page show, and what would you check before you trust it?

~~~spoiler
The page shows only what the file says, so the new route is missing from it. A missing route is a gap, but a wrong route is worse. Before you trust the description, compare its paths and status codes with the routes and answers the host really serves.
~~~

## Item 3: Production mode

A team deploys Express without setting `NODE_ENV` to `production`. What changes in the answers, and what stays the same?

~~~spoiler
Express runs in development mode by default, and that mode shows detailed error messages. Production mode turns them off. The routes, the bodies, and the status codes are the same in both modes, so a client sees no difference in what the contract promises.
~~~
