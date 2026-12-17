# One Contract, Five Local Hosts

The same loan calculator can run on many hosts. A host is the program that listens for requests, matches each one to a route, and sends the answer. This chapter builds the same contract on five of them: ASP.NET Core MVC controllers, ASP.NET Core Minimal APIs, FastAPI, Flask and Express.

The contract is the part that doesn't change. Every host answers the same routes, takes the same bodies, returns the same status codes and the same response envelope, and publishes the description you wrote in Chapter 14. What changes is how each host does routing, validation and errors, and how it builds its description.

Each host gets its own steps:

* Ping and Test, and the route that reads one quote.
* Creating a quote, and the errors a create can return.
* The description, checked in the host's own Swagger UI page.
* A short deployment step, covering what changes on a real server.

Each step is built in the host's own language, so the steps for one host appear together in the lesson runner. Chapters 16 to 18 add a console test harness, a browser client and a completed application for each host.
