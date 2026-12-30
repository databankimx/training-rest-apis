# Homework: Azure Functions

Each item is a design question. Write your answer first, then open the spoiler.

## Item 1: Where the in-process checks stop

A team runs the in-process checks for the function, and all five pass. After deployment, every request to the URL returns a 404. What could be wrong that the checks didn't test?

~~~spoiler
The checks call the function directly, so they never test the route. The URL, the function name, or the method in the trigger could be wrong. The checks would still pass, because they don't go through the host.
~~~

## Item 2: Why the library goes with the function

The runner makes the shared library importable, so the function imports it from the samples folder. Why does a deployed function app need the library inside its own package, and what would a shared server add as a risk?

~~~spoiler
A deployed function runs from its own package, with no access to the course folder. The library must travel with it. A shared server would add a network call with its own timeouts and failures, and the function would no longer work on its own.
~~~

## Item 3: Where the quotes would live

The quote store from Storing Resources in Memory can't be a variable inside the function. Name two places where the quotes could live so that every invocation sees the same quote, and say what each one costs.

~~~spoiler
A database service, such as Azure Table Storage or a database, keeps the quotes outside the function, so every invocation reads the same data. It costs a network call and a monthly charge. A variable inside the function is kept per instance, so two callers could see different quotes. A file on the function's local disk fails for the same reason.
~~~
