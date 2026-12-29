# Homework: Describing the API

Each item is a design question. Write your answer first, then open the spoiler.

## Item 1: Why two addresses?

A team asks why the description lists `/v1/loan-quotes` and `/v2/loan-quotes` instead of the plain `/loan-quotes`. Give one reason.

~~~spoiler
The plain address answers as version 1, but a caller who reads the description should see the exact address to call. Listing both versions means a caller never depends on the default, and the default can change without surprising anyone.
~~~

## Item 2: Adding a field

The team adds a `Currency` field to the quote answer. Which parts of the description change, and does the change need a new version?

~~~spoiler
The field is added to the examples and the schema of both versions. No new version is needed, because adding a field doesn't break a caller who doesn't read it. The example check still passes only if the server really returns the field, so the description and the server change together.
~~~

## Item 3: A documented code goes missing

The server stops sending 422 for a reused `Idempotency-Key`, but the description still lists it. Which check fails, and what does the failure tell the team?

~~~spoiler
The check "the documented 422 is real" fails, because it reuses a key with a different request and expects 422. The failure means the description and the server disagree. The team decides which one is right, then changes the other to match.
~~~
