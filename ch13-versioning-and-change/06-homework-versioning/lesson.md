# Homework: Versioning and Change

Each item is a design question. Write your answer first, then open the spoiler.

## Item 1: Safe or not?

A team wants to rename `TermMonths` to `Term`, and also to add a `TotalInterest` field. Which change is safe to ship in version 1, and which needs a new version? Give one reason.

~~~spoiler
Adding `TotalInterest` is safe, because callers that don't read it never notice it. The rename breaks any caller that reads `TermMonths`, so it needs a new version, and version 1 keeps the old name.
~~~

## Item 2: The address and the header disagree

A client calls `/v1/loan-quotes` and sends `API-Version: 2`. Which version answers, and why?

~~~spoiler
Version 1 answers, with a `200 OK`. The version in the address wins over the header. The address is the most specific instruction for this one request, and a header can be added by a shared client or a proxy without the caller noticing.
~~~

## Item 3: Why Vary?

Version 1 and version 2 return different bodies for the same quote. Why does a read answer also need `Vary: API-Version`, and why does each version need its own ETag?

~~~spoiler
A cache keys a saved answer by its address. The same address with a different `API-Version` header can give a different body, so `Vary: API-Version` tells the cache to keep one saved copy for each header value. Each version also needs its own ETag. Otherwise a version 1 ETag sent to version 2 could match, and the server would answer `304 Not Modified` with a body in the wrong shape.
~~~
