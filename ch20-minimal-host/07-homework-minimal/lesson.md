# Homework: The Minimal API Host

Each item is a question about the Minimal API host. Write your answer first, then open the spoiler to check it.

## Item 1: Routes beside their code or in controllers

A minimal API keeps each route next to its code, and an MVC host keeps the routes in controller classes. What do you gain from each arrangement, and what do you lose?

~~~spoiler
Minimal APIs keep a route and its code together, so a short API is easy to read in one file. The cost is that a large API can become one long file. Controllers group related routes into classes, which suits a large API, but a reader has to open a class to see a route's code.
~~~

## Item 2: Why the create route reads the body by hand

Minimal APIs can bind a body to a class on their own. The create route reads the body by hand instead. Why might that matter for the contract?

~~~spoiler
Automatic binding gives its own messages, and it checks the fields in its own order. The contract sets its messages and its order, so every host must give the same answer. Reading the body by hand keeps the checks and the messages the contract asks for.
~~~

## Item 3: Where each answer field comes from

A caller sends a create request with `"Amount": 10000`, `"AnnualRate": 0.06`, and `"TermMonths": 12`. Which fields of the answer come from the shared library, and which come from the store?

~~~spoiler
`MonthlyPayment` comes from `Payment.MonthlyPaymentFor`, the calculator in the shared library. `Id` and `Status` come from `QuoteStore.Add`. `TotalPaid` comes from `Answers.QuoteBody`, which works it out from the other fields.
~~~

## Item 4: Why the metadata doesn't change behavior

The description step adds `WithSummary` and `Produces` to each route. Why do those calls leave the answers the same?

~~~spoiler
The metadata only describes the routes. It doesn't run the route and it doesn't change what the route returns, so the answers stay the same. The description test checks that the routes appear in the description, which the metadata doesn't affect.
~~~

## Item 5: What a different host may change

Write a short note, in your own words, that answers this question: which parts of the Minimal API host may a different host do differently, and which parts must match the contract exactly?

Your note should mention the routes, the status codes, the field names, and the order of the checks. It should also name one thing from this chapter that a different framework would do with a different tool.

~~~spoiler
A different host may change how it is built: the framework, the project layout, how it reads the body, and the tool that writes the description. It must match the routes, the field names, the status codes, the response envelope, and the order of the checks. A good note names a specific case, such as Swashbuckle writing the description from route metadata, where a different host might write it from a file.
~~~
