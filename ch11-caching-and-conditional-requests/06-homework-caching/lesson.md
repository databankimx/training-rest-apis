# Homework: Caching and Conditional Requests

This homework has no automatic check. Write your answer first, then open the spoiler.

## Item 1: The unchanged quote

A client read the seed quote and kept its ETag, `"2a1eaf35788b6d36"`. It asks again with `If-None-Match` set to that ETag, and the quote hasn't changed. What status and body does it get, and what does it do with the copy it already has?

~~~spoiler
It gets `304 Not Modified` with no body. The ETag still matches, so the server has nothing new to send.

The client keeps its copy and uses it. The headers in the 304 can also refresh how long the copy stays good.
~~~

## Item 2: Missing quote, stale tag

A client sends an accept with an `If-Match` header to a quote whose Id doesn't exist. Which check decides the answer, and why can't the server check the ETag first?

~~~spoiler
The 404 decides it. The server needs the quote before it can work out the quote's ETag to compare with the header. With no quote, there's nothing to compare, so the server answers `404 Not Found`.

This is the first check in the order: the quote must exist, then its ETag must match, then it must not already be accepted.
~~~

## Item 3: Why no-cache on an accept

An accept changes a quote. Give one reason the accept answer should say `Cache-Control: no-cache`, instead of letting a client keep a copy of it for 60 seconds.

~~~spoiler
A copy of the accept answer could make a client show the quote as accepted, or act on it again, after the server has already changed its mind or the quote has changed since. `no-cache` tells the client to check with the server before it uses the answer again. It doesn't stop the client from storing the copy. It stops the client from using a stored copy without asking.
~~~

## Item 4: A list ETag for a quote off the page

A client reads page 1 of the list with `pageSize=5`. Someone adds a new quote on page 9. The page the client holds is the same, but the list's ETag changes, and the client gets the whole page again. Is that a problem? Could the server use a cheaper ETag that doesn't change?

~~~spoiler
It isn't a serious problem. The page did come back in full, so the client does more work than it needed to. The cost is one extra answer.

A cheaper ETag would have to know which quotes appear on which page, and it would have to change exactly when one of those quotes changed. That's easy to get wrong. A fingerprint of the whole answer is simple and always correct, because it changes whenever the client would see something different. The trade-off is that the server sometimes sends a page that didn't change for that client.
~~~
