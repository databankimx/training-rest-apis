# What the Table Compares

Some rows in the table differ because of the host. Others don't differ at all, because the contract is the same on every host.

## What comes from the host

* How a route is written. MVC uses attributes, Minimal API uses method calls, and the Python and JavaScript hosts use decorators or calls. The route is the same URL in every case.
* Where the description comes from. FastAPI builds its description and docs page in. Flask gets it from flask-smorest. The Lambda host publishes an OpenAPI file, because a single function has no page of its own.
* Where the service runs. A server runs all the time and holds memory. A function runs per call and holds nothing between calls.
* How the body reaches the code. A framework parses it for you, or the code reads a string from the event or request object.

## What comes from the contract

* The URLs, the methods, and the status codes. Status Codes set them, and every host uses them.
* The request and response shapes. Bodies and Errors set them, and the hosts return the same keys.
* The rules for a valid loan. The shared library holds them, so each host checks the same terms.

## What to take from this

A difference in the table is a fact about the host. It is not a fact about the API. A team that chooses a host changes how it builds the API, but not what the API promises to a caller.
