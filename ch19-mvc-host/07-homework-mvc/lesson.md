# Homework: The ASP.NET Core MVC Host

Each item is a question about the MVC host. Write your answer first, then open the spoiler to check it.

## Item 1: Attributes or a separate description file

The MVC host describes its routes with attributes on each action. A host could also keep the description in a separate file. What do you gain by using attributes, and what do you lose?

~~~spoiler
The attributes sit next to the code they describe, so a route and its answers change together. The cost is that the description is spread over the controllers, and a reader has to look at several files to see the whole API. A separate file keeps the whole description in one place, but it can drift from the code unless someone keeps the two in step.
~~~

## Item 2: Why the create body is read by hand

MVC can bind a body to a class on its own. The create route reads the body by hand instead. Why might that matter for the contract?

~~~spoiler
MVC's own binding gives its own messages, and it checks the fields in its own order. The contract sets its messages and its order, so every host must give the same answer. Reading the body by hand keeps the checks and the messages the contract asks for.
~~~

## Item 3: Where each answer field comes from

A caller sends a create request with `"Amount": 10000`, `"AnnualRate": 0.06`, and `"TermMonths": 12`. Which fields of the answer come from the shared library, and which come from the store?

~~~spoiler
`MonthlyPayment` comes from `Payment.MonthlyPaymentFor`, the calculator in the shared library. `Id` and `Status` come from `QuoteStore.Add`. `TotalPaid` comes from `Answer`, which works it out from the other fields.
~~~

## Item 4: Why the attributes don't change behavior

The description step adds `ProducesResponseType` attributes to every action. Why do those attributes leave the answers the same, and why does the test for the description still pass?

~~~spoiler
The attributes only describe the answers. They don't run and they don't change what the action returns, so the answers are the same. The description test checks that the routes appear in the description, which the attributes don't affect.
~~~

## Item 5: What a different host may change

Write a short note, in your own words, that answers this question: which parts of the MVC host may a different host do differently, and which parts must match the contract exactly?

Your note should mention the routes, the status codes, the field names, and the order of the checks. It should also name one thing from this chapter that a different framework would do with a different tool.

~~~spoiler
A different host may change how it is built: the framework, the project layout, how it reads the body, and the tool that writes the description. It must match the routes, the field names, the status codes, the response envelope, and the order of the checks. A good note names a specific case, such as Swashbuckle writing the description from attributes, where a different host might write it from a file.
~~~
