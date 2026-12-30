# Homework: The Flask Host

Each item is a question about the Flask host. Write your answer first, then open the spoiler to check it.

## Item 1: Hand-written checks or a validation library

The Flask host checks each body by hand. A validation library could check the same body with a schema. What do you gain by writing the checks out, and what do you lose?

~~~spoiler
Writing the checks out keeps the messages and the order the contract sets, so every host gives the same answers. The cost is more code to read and keep in step with the contract. A schema is shorter, but its messages and order belong to the library, so the host must adapt to them.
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

## Item 4: Why the routes moved to blueprints

In the description step, every route moved onto a blueprint. Why did the routes have to move, and why did their behavior stay the same?

~~~spoiler
flask-smorest describes only the routes on a blueprint, so routes on the plain app would be missing from the description. Moving a route changes only how it is registered. Its function, its checks, and its answers stay the same, which is why the tests still pass.
~~~

## Item 5: What a different host may change

Write a short note, in your own words, that answers this question: which parts of the Flask host may a different host do differently, and which parts must match the contract exactly?

Your note should mention the routes, the status codes, the field names, and the order of the checks. It should also name one thing from this chapter that a different framework would do with a different tool.

~~~spoiler
A different host may change how it is built: the framework, the project layout, how it reads the body, and the tool that writes the description. It must match the routes, the field names, the status codes, the response envelope, and the order of the checks. A good note names a specific case, such as flask-smorest writing the description from the blueprints, where a different host might write it from a file.
~~~
