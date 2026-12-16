
# Storing Resources in Memory

In Chapter 2 the server answered each request and forgot it. That's fine for an action, where the result is all the caller needs. A loan quote is different. The customer wants to save it, come back to it, change its term, and accept it. Keeping quotes means the server has to hold them between requests.

This chapter gives the server a place to hold them. The place is an in-memory store, a plain collection inside the server process. It's the simplest storage there is, which makes it a good way to see what a resource API needs before a database enters the picture. The quote routes use the same rules as the calculation endpoint: the body is read and checked, the errors are collected, and every answer has the same envelope.

The steps run in order. Each one adds routes to the same server, and each has a check that runs against it. By the end you have create, read, update, delete, and acceptance for a loan quote. The last steps describe what the store doesn't do, and then the summary ties the chapter together.
