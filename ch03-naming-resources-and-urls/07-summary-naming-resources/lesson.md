# Summary: Naming Resources and URLs

This chapter covered how a resource design names things, what the server keeps behind each name, and the URL patterns that cause trouble. Here are the rules in one list.

## The rules

* Name the thing in the URL, and let the method say what to do with it.
* Use a plural collection, such as `/loan-quotes`, and an identifier for one item, such as `/loan-quotes/{id}`.
* The server assigns the identifier when it creates the item. The caller reads it from the `Location` header.
* Keep paths lowercase, with hyphens between words.
* Nest a child under its parent only when the child exists only inside that parent. Stop at one level, and give a child its own address when it has an identity of its own.
* Don't put verbs in paths, file extensions in the address, identity in the query string, or a second address for the same thing.
* The server keeps the identifier, the terms, and the payment for each quote. It recalculates the payment whenever the terms change, and the caller can't set it.

The store that holds these records is in memory for this tutorial. Chapter 7 covers it.

## Check yourself

```quiz
Which URL names a thing rather than an action?
○ POST /createQuote
→ The verb is in the path, and POST already means create.
◉ POST /loan-quotes
→ Right. The URL names the collection, and POST adds a quote to it.
○ GET /getQuote?id=42
→ The verb is in the path again, and the identifier is in the query string.
○ POST /loan-quotes/42/delete
→ That's an action at the end of the URL, and DELETE already says delete.
```

```quiz
Who sets the identifier of a new quote?
○ The caller, in the request body
→ In this design, the caller never picks the identifier.
○ The caller, in the URL
→ The URL for a new quote is the collection, so the caller has no identifier to put there.
○ A counter that the client increments
→ A counter tells outsiders how many quotes exist, so the server uses a GUID instead.
◉ The server, when it creates the quote
→ Right. The server assigns the identifier, and the Location header tells the caller where the quote lives.
```

```quiz
Which URL is the best one for the payment schedule of one quote?
◉ GET /loan-quotes/{id}/payment-schedule
→ Right. The schedule belongs to the quote, so it nests one level under it.
○ GET /get-schedule?quoteId={id}
→ That has a verb in the path, and the identifier sits in the query string.
○ GET /loan-quotes/{id}/schedule.json
→ A file extension puts the format in the address, and the Accept header is the right place for it.
○ GET /customers/{id}/loan-quotes/{id}/payment-schedule
→ Three levels is too deep. The quote's own URL is enough to reach the schedule.
```

---
