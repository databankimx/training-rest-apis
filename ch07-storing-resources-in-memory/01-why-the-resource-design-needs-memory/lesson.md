# Why the Resource Design Needs Memory

A quote is created by one request and read back by a later one. Between those two requests, the server has to remember the quote. Nothing in HTTP does that for it. Each request arrives on its own, and the server starts from nothing every time.

That's the first thing the resource design asks of a server, and it's the reason this chapter exists. The action design from Chapter 2 asks for nothing of the kind. A `POST /calculate-payment` works out the payment and forgets the request, so there's nothing to remember and no store to build.

Keep the two designs in mind as you read the rest of this chapter. Every step here is a cost of the resource design, and the action design doesn't pay it. That's a trade-off, not a verdict. A quote a customer will come back to needs memory. An answer nobody revisits doesn't.

---
