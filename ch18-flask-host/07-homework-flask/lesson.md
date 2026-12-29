# Homework: The Flask Host

Each item is a design question. Write your answer first, then open the spoiler.

## Item 1: Checks by hand or a library?

Flask doesn't check the shape of a body by itself. flask-smorest uses marshmallow for that, but this host does the checks by hand. What do you gain by keeping them visible, and what do you give up?

~~~spoiler
Checks written by hand show every answer the contract requires, and each message is the contract's message. A validation library takes less typing, but its rules and messages are its own. Either way, the answers must match the contract.
~~~

## Item 2: A helper route with no description

A team checks the Flask description and finds the loan routes but not a helper route it added outside the blueprint. Why does the description leave that route out, and what would you check before you trust the description?

~~~spoiler
flask-smorest describes only the routes on a blueprint, so a route outside one never appears. Before you trust the description, compare its paths with the routes the host really serves, and make sure every route a client needs sits on the blueprint.
~~~

## Item 3: Debug mode on a real server

A client sends a bad request to a Flask host, and the answer includes a traceback. What is wrong, and what changes on a real server?

~~~spoiler
Debug mode shows the traceback to anyone who makes a request. Keep it off on a real server. The built-in server is for development, so run the app through a WSGI server in production.
~~~
