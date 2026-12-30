# Why the Resource Design Does Not Fit

Storing Resources in Memory kept quotes in a store. A `POST /loan-quotes` added a quote to a dictionary, and a later `GET` found it there. That worked because one server process stayed running and kept the dictionary in its memory.

A Lambda function doesn't work that way.

* Each request is one invocation. The platform starts a copy of the function, runs it once, and may throw the copy away.
* Two requests at the same moment can run in two copies, and those copies don't share memory.
* A copy that handled an earlier request may not exist when the next one arrives.

So a dictionary inside the function is not a store. A quote created by one invocation could be missing from the next one.

The calculation action from The Calculation as an Action has no stored state. It takes the terms, calculates the payment, and returns it. Nothing has to survive between calls, so the action fits a function.

* Use a function for work that needs only its input, such as the calculation.
* Keep state in a service built for it, such as a database, when a resource must be read later.
