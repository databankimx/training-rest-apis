# Homework: Design Review

Each item is a review question. Write your answer first, then open the spoiler.

## Item 1: A list that grows

A team's API returns every loan quote in one response. The list has grown to thousands of quotes, and the response is slow. Which part of the checklist covers this, and what should the team add?

~~~spoiler
Part 3, paging and sorting, from Collections: Paging and Sorting. The team should add paging with a default page size and a maximum, and a link to the next page. The response should say how to reach the next page.
~~~

## Item 2: A retry that duplicates

A client that times out on a POST to create a quote retries it. The service now has two quotes for one request. Which part of the checklist covers this, and what fixes it?

~~~spoiler
Part 3, retries and idempotency, from Retries and Idempotency. An idempotency key, sent with the request and stored with the quote, lets the service return the first quote when the same key arrives again.
~~~

## Item 3: A change that breaks callers

A team renames a field in its response from `MonthlyPayment` to `Payment`. Callers start to fail. Which part of the checklist covers this, and what rule should the team follow?

~~~spoiler
Part 3, versioning and change, from Versioning and Change. Renaming a field is a change that breaks callers. The team should add the new name alongside the old one, tell callers, and remove the old one only in a new version.
~~~
