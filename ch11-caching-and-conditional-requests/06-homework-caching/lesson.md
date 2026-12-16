# Homework: Caching and Conditional Requests

Each item is a design question, and there's no automatic check for it. Write your answer first, then open the spoiler.

## Item 1: Same ETag, different quote

A server builds its ETag from the quote's Id alone. Give one scenario where a client ends up with the wrong quote.

~~~spoiler
A quote changes, but its Id doesn't, so the ETag stays the same. The client's copy is out of date, and a `304` tells it the copy is current. The client keeps the old terms. The ETag has to cover every field a client could see change.
~~~

## Item 2: The stale read

Quotes are cached with `max-age=60`. A client reads a quote at 12:00:00 and sees it `Open`. At 12:00:30 another client accepts it. At 12:00:45 the first client decides to accept it too. What happens, and why is that safe?

~~~spoiler
The first client's cache still says the quote is open, so it sends the accept with the old ETag in `If-Match`. The server compares that ETag with the current one, finds they differ, and answers `412 Precondition Failed`. The client then reads the quote again. The cache can be wrong for up to 60 seconds, and `If-Match` stops a stale read from becoming a bad write.
~~~

## Item 3: Why not always 304?

Someone suggests the server skip the ETag check and answer `304` to every `GET`, so clients never download anything twice. Give one reason that's wrong.

~~~spoiler
A `304` says the client's copy is current. Sending it without checking tells the client that a stale copy is current, and the client goes on using it. The server has to compare the tags before it claims the copy is current.
~~~
