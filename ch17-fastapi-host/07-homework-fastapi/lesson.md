# Homework: The FastAPI Host

Each item is a question about the FastAPI host. Write your answer first, then open the spoiler to check it.

## Item 1: Why the host checks bodies by hand

The FastAPI host reads each body and checks it in its own code, instead of declaring a model for the body. Why might that be the right choice for this API?

~~~spoiler
A model would give FastAPI's own messages and its own order of checks. The contract sets the messages and the order, so writing the checks out keeps every host matched to the same answers.
~~~

## Item 2: A body that is not JSON

A caller sends a create request with a Content-Type of text/plain. Which status does the host send, and why does it not try to read the body as JSON?

~~~spoiler
The host sends 415 Unsupported Media Type. `is_json` returns false, so `read_body` sends the answer and returns before any JSON is read.
~~~

## Item 3: Where each answer field comes from

A caller sends a create request with `"Amount": 10000`, `"AnnualRate": 0.06`, and `"TermMonths": 12`. Which fields of the answer come from the calculator, and which come from the store?

~~~spoiler
`MonthlyPayment` comes from `monthly_payment`, the calculator. `Id` and `Status` come from `store.add`. `TotalPaid` comes from `view`, which works it out from the other fields.
~~~

## Item 4: Why TotalPaid is not stored

Why does the host send `TotalPaid` in every quote answer, when the store does not keep it?

~~~spoiler
The contract requires `TotalPaid` in every quote answer. Working it out in `view` from `MonthlyPayment` and `TermMonths` means the store never holds a copy that could drift out of step with the other fields.
~~~

## Item 5: What FastAPI writes for you

FastAPI builds the description from the routes. What would be missing from the description if a route had no docstring and no title?

~~~spoiler
The route would still appear, with its path and method, but it would have no words to explain it on the Swagger page. A reader would have to read the code to learn what the route does, so a clear docstring is part of the description.
~~~

## Item 6: What a different host may change

Write a short note, in your own words, that answers this question: which parts of the FastAPI host may a different host do differently, and which parts must match the contract exactly?

Your note should mention the routes, the status codes, the field names, and the order of the checks. It should also name one thing from this chapter that a different framework would do with a different tool.

~~~spoiler
A different host may change how it is built: the framework, the project layout, how it reads the body, and the tool that writes the description. It must match the routes, the field names, the status codes, the response envelope, and the order of the checks. A good note names a specific case, such as FastAPI writing the description from the code, where a different host might write it from a file.
~~~
