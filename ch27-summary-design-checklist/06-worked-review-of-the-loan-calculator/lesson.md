# Worked Review of the Loan Calculator

This step reviews the loan calculator against the checklist. It shows the review as a list of answers, so you can see what a finished review looks like.

## Part 1: resources, methods and status codes

* The loan quote is a resource, at `/loan-quotes`. The payment calculation is an action, at `/calculate-payment`.
* The quote's identifier is in its URL, at `/loan-quotes/{id}`.
* Creates use POST, and reads use GET.
* A valid quote returns 201. A bad body returns 400, and so does a loan that fails the rules.

## Part 2: bodies, storage and actions

* The bodies are JSON, and each error has the same shape.
* The quotes are kept in memory. A restart loses them, and the course says so.
* The calculation action stores nothing, so it is safe on any host.

## Part 3: behavior every API needs

* Paging: check whether the quote collection is paged, as Collections: Paging and Sorting teaches. If it isn't, record it as a gap.
* Caching: check whether responses set `Cache-Control` and an `ETag`, as Caching and Conditional Requests teaches. If they don't, record the gap.
* Retries: a retried POST can create two quotes. Retries and Idempotency names this risk. Check whether an idempotency key is in place. If it isn't, record the gap.

## Part 4: platforms and tests

* The calculator runs on seven hosts. The harness checks each one.
* The choice of host depends on the team. Choosing a Platform gives the conditions.

## What the review shows

A review that answers every question has three kinds of answer: done, done with a known gap, and not yet decided. The calculator review has gaps in paging, caching and retries, and the course names them. A team that reviews its own API should name its gaps the same way.
