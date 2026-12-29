# Homework: The ASP.NET Core MVC Host

Each item is a design question. Write your answer first, then open the spoiler.

## Item 1: Attributes or calls?

MVC writes each route as an attribute on a controller method. Minimal APIs write each route as a call. A team asks which of these differences are fine to keep and which must match the contract. Give one example of each kind.

~~~spoiler
How a route is declared is the host's own choice, because it is a framework tool. The routes, the JSON bodies, the status codes, and the response shape must match the contract, or a client written for another host fails on this one.
~~~

## Item 2: A route left out of the filter

The MVC host filters its description in one place, in `DocInclusionPredicate`. A developer adds a new action and forgets to add it to the list. What does the page show, and how would you catch the mistake?

~~~spoiler
The page leaves the new action out. The description is then incomplete, but it is not wrong. To catch the mistake, compare the documented paths and status codes with the answers the host really gives, using checks that run against the host.
~~~

## Item 3: A changed status code

A developer changes the create route so it answers 200 instead of 201, but the description still shows 201. What is wrong, and what check would catch it?

~~~spoiler
The description now promises an answer the host no longer gives, which is worse than a gap. A check that compares each documented status code with the real answer fails as soon as the two differ.
~~~
