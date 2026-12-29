# Homework: The Express Host

Each item is a question about the Express host. Write your answer first, then open the spoiler to check it.

## Item 1: Why the body is read as text

The host reads every body as text before it parses it. Why does that order matter for the checks?

~~~spoiler
The checks need to see the raw text. The host can then check the Content-Type and the JSON itself, and send the contract's clear errors. If the body were parsed for it first, a body that is not JSON would fail in a less useful way, and the host would have no clear answer to send.
~~~

## Item 2: A body that is not JSON

A caller sends a create request with a Content-Type of text/plain. Which status does the host send, and why does it not try to read the body as JSON?

~~~spoiler
The host sends 415 Unsupported Media Type. `isJson` returns false, so `readBody` sends the answer and returns `null` before any `JSON.parse` runs.
~~~

## Item 3: Where each answer field comes from

A caller sends a create request with `"Amount": 10000`, `"AnnualRate": 0.06`, and `"TermMonths": 12`. Which fields of the answer come from the calculator, and which come from the store?

~~~spoiler
`MonthlyPayment` comes from `monthlyPayment`, the calculator. `Id` and `Status` come from `addQuote`, the store. `TotalPaid` comes from `view`, which works it out from the other fields.
~~~

## Item 4: Why TotalPaid is not stored

Why does the host send `TotalPaid` in every quote answer, when the store does not keep it?

~~~spoiler
The contract requires `TotalPaid` in every quote answer. Working it out in `view` from `MonthlyPayment` and `TermMonths` means the store never holds a copy that could drift out of step with the other fields.
~~~

## Item 5: The order of the Swagger routes

The Swagger page is served at `/docs`. What would go wrong if the host registered the stock page from the Swagger library before its own description?

~~~spoiler
The stock page would answer `/docs` first, and a browser would show a sample API instead of this one. Routes are matched in the order they are added, so the host's own description must be registered first.
~~~

## Item 6: What a different host may change

Write a short note, in your own words, that answers this question: which parts of the Express host may a different host do differently, and which parts must match the contract exactly?

Your note should mention the routes, the status codes, the field names, and the order of the checks. It should also name one thing from this chapter that a different framework would do with a different tool.

~~~spoiler
A different host may change how it is built: the framework, the project layout, the way it reads the body, and the tool that writes the description. It must match the routes, the field names, the status codes, the response envelope, and the order of the checks. The reader of the note should be able to point to a specific case, such as the body reader that Express provides, which a framework such as FastAPI replaces with its own.
~~~
