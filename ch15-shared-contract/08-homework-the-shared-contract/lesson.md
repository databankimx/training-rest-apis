# Homework: The Shared Contract

Each item is a design question. Write your answer first, then open the spoiler.

## Item 1: A friendlier field name

One team renames `TermMonths` to `Months` on its host, because the framework's naming convention prefers it. Is that a problem, and why?

~~~spoiler
Yes. The field names are part of the contract. A client that sends `TermMonths` gets an error, or its term is ignored, so the change breaks the client even though the host is internally consistent.
~~~

## Item 2: A 200 with an error

A host answers 200 OK with `Success` set to `false` when the body is invalid. What is wrong with that?

~~~spoiler
The contract says a bad body gets 400 Bad Request. A 200 says the request worked, which misleads the caller and any cache or proxy that trusts the code. The `Success` flag and the status code must agree.
~~~

## Item 3: Two orders of the same messages

Two hosts report the errors for the same bad body in a different order. Is that a real difference, and what would fix it?

~~~spoiler
Yes. The order is part of the contract, so a test that compares the lists fails on one host. Both hosts should run the checks in the order the contract sets, with the same messages.
~~~
