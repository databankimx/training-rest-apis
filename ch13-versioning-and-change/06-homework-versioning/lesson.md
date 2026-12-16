# Homework: Versioning and Change

Each item is a design question. Write your answer first, then open the spoiler.

## Item 1: Safe or not?

A team wants to rename `TermMonths` to `Term`, and also to add a `TotalInterest` field. Which change is safe to ship in version 1, and which needs a new version? Give one reason.

~~~spoiler
Adding `TotalInterest` is safe, because callers that don't read it never notice it. The rename breaks any caller that reads `TermMonths`, so it needs a new version, and version 1 keeps the old name.
~~~

## Item 2: A conflicting request

A client calls `/v1/loan-quotes` and sends `Api-Version: 2`. What should the server answer, and why does it refuse instead of picking one?

~~~spoiler
It answers `400 Bad Request`, with the message that the URL and the header must match. The server can't tell which version the caller meant, and guessing could give the caller a field name its code doesn't expect.
~~~

## Item 3: Why Vary?

Version 2 and version 1 share an ETag rule, and they return different bodies for the same quote. Why does a read answer need `Vary: Api-Version`?

~~~spoiler
A cache keeps the body it got for an address. Without `Vary`, a cache could hold a version 1 body and hand it to a version 2 caller who sends the same address with the same ETag. `Vary: Api-Version` tells the cache to keep one copy for each version.
~~~
