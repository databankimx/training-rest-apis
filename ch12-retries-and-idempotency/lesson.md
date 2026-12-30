# Retries and Idempotency

A client sends a `POST` to create a quote. The server creates the quote, and then the response is lost on the way back. It might be a dropped network connection, a timeout, or a restart. The client doesn't know whether the quote exists. Sending the request again seems safe, but the second request creates a second quote.

`GET`, `PUT`, and `DELETE` can be sent again safely, because the same request gives the same result. `POST` can't, by default. This chapter adds an idempotency key to the two `POST` routes that change data: the create and the accept. The client picks a value and sends the same key with every attempt. The server remembers the answer for each key, so a retry gets that answer back and creates nothing new.

Two more pieces finish the chapter. Some answers mean "try again later," and `Retry-After` tells the client how long to wait. And a key can be misused, so the server refuses a key that arrives with a different request instead of quietly replaying the old answer.

Each lesson changes the same two routes, and the homework and the summary come last.
