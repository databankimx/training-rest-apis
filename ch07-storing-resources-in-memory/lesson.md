# Storing Resources in Memory

In Chapter 2 the server answered each request and forgot it. That's fine for an action, where the result is all the caller needs. A loan quote is different. The customer wants to save it, come back to it, change its term, and accept it. Keeping quotes means the server has to hold them between requests.

This chapter gives the server a place to hold them. The place is an in-memory store, a plain collection inside the server process. It's the simplest storage there is, which makes it a good way to see what a resource API needs before a database enters the picture. The quote routes use the same rules as the calculation endpoint: the body is read and checked, the errors are collected, and every answer has the same envelope.

The lessons build on each other, and each one adds routes to the same server. The lesson The Store sets up the collection. The lessons Create a Quote, Read a Quote, Change a Quote, Delete a Quote, and Accept a Quote add the routes, one for each operation. The lesson What the Store Does Not Do describes the limits of the design, the homework asks you to work with them, and the summary ties the chapter together.
