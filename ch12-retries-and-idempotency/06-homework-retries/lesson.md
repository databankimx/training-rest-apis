# Homework: Retries and Idempotency

Each item is a design question, and there's no automatic check for it. Write your answer first, then open the spoiler.

## Item 1: The lost response

A client sends a create. The server makes the quote, but the response is lost. The client retries without a key. Name what goes wrong, and say what the key changes.

~~~spoiler
The retry makes a second quote, and the client now has two quotes it meant to make only one of. The key changes what the server does with the retry: it finds the saved answer and returns it, so no second quote is made. The client gets the same `Id` both times.
~~~

## Item 2: Why 422 and not a silent replay?

A reused key arrives with a different amount. Someone suggests that the server replay the old answer, since it's the same key. Give one reason that's wrong.

~~~spoiler
The replay would tell the client its new request succeeded, with the old amount. The client would believe it has a quote for the new amount when it has the old one. A `422` says the key and the request don't match, so the client can see the problem and fix it.
~~~

## Item 3: Why replay before the limit?

The replay check runs before the rate limit. Give one reason this order is right, and one reason the other order would be wrong.

~~~spoiler
A replay creates nothing, so it doesn't use any of the limit, and refusing it would be a false "wait." If the limit ran first, a client that had already been answered could be told to wait 60 seconds for an answer it already has. The rate limit exists to protect the server from new work, and a replay is no new work.
~~~
