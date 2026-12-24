# Homework: Quote Lifecycle

This homework has no grade. Its answer keys are in spoilers, so check your work after you try each part.

## Part 1: Predict the answers

Run these requests in order against a fresh server. The quote's Id is the seed quote's Id. Before you run each request, write down the status code it should return.

1. `GET /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7`
2. `POST /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance`
3. `PUT /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7` with a body that changes the term to 24
4. `POST /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7/acceptance` again
5. `DELETE /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7`
6. `GET /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7`

~~~spoiler
1. `200 OK`. The quote is open.
2. `200 OK`. The status changes to `Accepted`.
3. `409 Conflict`. An accepted quote can't be changed.
4. `409 Conflict`. A second accept is refused.
5. `204 No Content`. Delete is allowed on an accepted quote.
6. `404 Not Found`. The quote is gone.
~~~

## Part 2: Close the race

Read the section What the Store Does Not Do again, and then answer these questions about the C# acceptance route.

* Which two statements in `QuotesController.AcceptQuote` form the race?
* What would a `lock` around both statements do, and why would the lock object have to be the same for every request?
* Does the same race exist for a `PUT` and an accept on the same quote? Explain your answer.

~~~spoiler
* The statements are the `quote.Status == "Accepted"` check and the call to `QuoteStore.Accept`. Between them, another request can change the status.
* A `lock` makes the check and the write one step for one thread at a time. The lock object must be the same for every request, usually a `private static readonly object` in `QuoteStore`, because a lock on different objects protects nothing.
* Yes. The `PUT` route reads the status, checks it, and then replaces the quote. An accept that runs between the read and the replace can change the status, and the `PUT` would then replace the quote with the old status. The same lock covers both routes.
~~~

## Part 3: Argue the delete rule

The delete route allows deleting an accepted quote. Write two or three sentences for each side. Argue for allowing it, then argue for refusing it with a `409 Conflict`. Then say which side you would choose for a real loan office and why.

~~~spoiler
For allowing it: the customer may change their mind, and the store should let a caller remove a quote they no longer want. For refusing it: a customer may have acted on the accepted terms, and removing the record leaves no proof of what was agreed. A reasonable choice for a real loan office is to refuse the delete, or to record the withdrawal as a new fact instead of removing the quote. Any answer that gives a reason and admits the cost of the other choice is a good one.
~~~
